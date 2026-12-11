using System.Globalization;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace RETSYS.Web.Services.Pagamentos
{
    /// <summary>Configuração da APLICAÇÃO RETSYS no Mercado Pago Developers (variáveis de ambiente do container).</summary>
    public sealed class OpcoesMercadoPago
    {
        /// <summary>MERCADOPAGO_CLIENT_ID — "Client ID" da aplicação (Credenciais de produção).</summary>
        public string? ClientId { get; init; }
        /// <summary>MERCADOPAGO_CLIENT_SECRET — "Client Secret" da aplicação.</summary>
        public string? ClientSecret { get; init; }
        /// <summary>MERCADOPAGO_REDIRECT_URI — URL de retorno do OAuth cadastrada na aplicação.</summary>
        public string? RedirectUri { get; init; }
        /// <summary>MERCADOPAGO_WEBHOOK_SECRET — "assinatura secreta" gerada ao salvar o webhook no painel.</summary>
        public string? WebhookSecret { get; init; }
        /// <summary>RETSYS_URL_PUBLICA — endereço público usado nas notification_url (ex.: https://wo-retsys.tech).</summary>
        public string? UrlPublica { get; init; }
        /// <summary>MERCADOPAGO_API_URL / MERCADOPAGO_AUTH_URL — só para testes com simulador.</summary>
        public string ApiUrl { get; init; } = "https://api.mercadopago.com";
        public string AuthUrl { get; init; } = "https://auth.mercadopago.com.br";

        public bool OAuthConfigurado => !string.IsNullOrWhiteSpace(ClientId) && !string.IsNullOrWhiteSpace(ClientSecret) && !string.IsNullOrWhiteSpace(RedirectUri);

        public static OpcoesMercadoPago DoAmbiente() => new()
        {
            ClientId = Env("MERCADOPAGO_CLIENT_ID"),
            ClientSecret = Env("MERCADOPAGO_CLIENT_SECRET"),
            RedirectUri = Env("MERCADOPAGO_REDIRECT_URI"),
            WebhookSecret = Env("MERCADOPAGO_WEBHOOK_SECRET"),
            UrlPublica = Env("RETSYS_URL_PUBLICA")?.TrimEnd('/'),
            ApiUrl = (Env("MERCADOPAGO_API_URL") ?? "https://api.mercadopago.com").TrimEnd('/'),
            AuthUrl = (Env("MERCADOPAGO_AUTH_URL") ?? "https://auth.mercadopago.com.br").TrimEnd('/'),
        };

        private static string? Env(string nome)
        {
            var v = Environment.GetEnvironmentVariable(nome);
            return string.IsNullOrWhiteSpace(v) ? null : v.Trim();
        }
    }

    public sealed class ErroMercadoPago : Exception
    {
        public int Status { get; }
        public ErroMercadoPago(int status, string mensagem) : base(mensagem) => Status = status;
    }

    public sealed record TokenMercadoPago(string AccessToken, string? RefreshToken, int ExpiraEmSegundos, string? UserId, bool LiveMode);
    public sealed record ContaMercadoPago(string Id, string Nome, string? Email);
    public sealed record TerminalPoint(string Id, string? Modo);

    /// <summary>Estado de um pagamento/order consultado na API, já normalizado para o RETSYS.</summary>
    public sealed record SituacaoPagamento(
        string StatusRetsys, string? StatusOriginal, string? Detalhe, string? ExternalReference,
        string? PagamentoId, string? TipoPagamento, string? Bandeira, int? Parcelas, string? CodigoAutorizacao,
        string? Nsu, string? UltimosDigitos, decimal? ValorPago, DateTime? AprovadoEm);

    /// <summary>
    /// Cliente HTTP da API do Mercado Pago (Brasil). Usa SEMPRE o access token da ótica (conta do lojista),
    /// nunca uma conta da plataforma: o dinheiro vai direto para a ótica.
    /// Endpoints conferidos na documentação oficial e no SDK .NET oficial (v3.8.0) em 12/2026 — ver docs/pagamentos.md.
    /// </summary>
    public sealed class ClienteMercadoPago
    {
        public const string NomeHttpClient = "mercadopago";
        private static readonly JsonSerializerOptions Json = new() { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower };

        private readonly IHttpClientFactory _http;
        private readonly OpcoesMercadoPago _opcoes;

        public ClienteMercadoPago(IHttpClientFactory http, OpcoesMercadoPago opcoes)
        {
            _http = http;
            _opcoes = opcoes;
        }

        public OpcoesMercadoPago Opcoes => _opcoes;

        // ------------------------------------------------------------------ OAuth

        /// <summary>URL para onde o gestor é levado ao clicar "Conectar com Mercado Pago" (com PKCE S256).</summary>
        public string UrlAutorizacao(string state, string codeVerifier)
        {
            var challenge = Base64Url(SHA256.HashData(Encoding.ASCII.GetBytes(codeVerifier)));
            return $"{_opcoes.AuthUrl}/authorization?client_id={Uri.EscapeDataString(_opcoes.ClientId!)}&response_type=code&platform_id=mp" +
                   $"&state={Uri.EscapeDataString(state)}&redirect_uri={Uri.EscapeDataString(_opcoes.RedirectUri!)}" +
                   $"&code_challenge={challenge}&code_challenge_method=S256";
        }

        public static string NovoCodeVerifier() => Base64Url(RandomNumberGenerator.GetBytes(48));

        public Task<TokenMercadoPago> TrocarCodigoAsync(string code, string codeVerifier, CancellationToken ct) =>
            ObterTokenAsync(new
            {
                client_id = _opcoes.ClientId,
                client_secret = _opcoes.ClientSecret,
                grant_type = "authorization_code",
                code,
                redirect_uri = _opcoes.RedirectUri,
                code_verifier = codeVerifier
            }, ct);

        public Task<TokenMercadoPago> RenovarAsync(string refreshToken, CancellationToken ct) =>
            ObterTokenAsync(new
            {
                client_id = _opcoes.ClientId,
                client_secret = _opcoes.ClientSecret,
                grant_type = "refresh_token",
                refresh_token = refreshToken
            }, ct);

        private async Task<TokenMercadoPago> ObterTokenAsync(object corpo, CancellationToken ct)
        {
            var r = await EnviarAsync(HttpMethod.Post, "/oauth/token", null, corpo, null, ct);
            return new TokenMercadoPago(
                Texto(r, "access_token") ?? throw new ErroMercadoPago(502, "Resposta do OAuth sem access_token."),
                Texto(r, "refresh_token"),
                (int?)Numero(r, "expires_in") ?? 15552000,
                Texto(r, "user_id"),
                r?["live_mode"]?.GetValue<bool>() ?? true);
        }

        public async Task<ContaMercadoPago> ObterContaAsync(string token, CancellationToken ct)
        {
            var r = await EnviarAsync(HttpMethod.Get, "/users/me", token, null, null, ct);
            var nome = string.Join(" ", new[] { Texto(r, "first_name"), Texto(r, "last_name") }.Where(s => !string.IsNullOrWhiteSpace(s)));
            if (string.IsNullOrWhiteSpace(nome)) nome = Texto(r, "nickname") ?? "Conta Mercado Pago";
            return new ContaMercadoPago(Texto(r, "id") ?? "", nome, Texto(r, "email"));
        }

        // ------------------------------------------------------------------ Pix na tela

        /// <summary>
        /// Pix pela API de Orders (type "online"), a API atual do Mercado Pago — a de Payments será descontinuada.
        /// Não há notification_url por order: a confirmação chega pelo webhook do painel (evento "Order") ou pela consulta.
        /// </summary>
        public async Task<(string Id, string CopiaECola, string? QrBase64, string? Ticket)> CriarPixAsync(
            string token, decimal valor, string descricao, string referencia, string emailPagador, string? nomePagador,
            int minutosValidade, string chaveIdempotencia, CancellationToken ct)
        {
            var valorTexto = Math.Round(valor, 2).ToString("0.00", CultureInfo.InvariantCulture);
            var pagador = new JsonObject { ["email"] = emailPagador };
            if (!string.IsNullOrWhiteSpace(nomePagador)) pagador["first_name"] = Corta(nomePagador.Trim().Split(' ')[0], 60);

            var corpo = new JsonObject
            {
                ["type"] = "online",
                ["processing_mode"] = "automatic",
                ["total_amount"] = valorTexto,
                ["external_reference"] = referencia,
                ["description"] = Corta(descricao, 150),
                ["payer"] = pagador,
                ["transactions"] = new JsonObject
                {
                    ["payments"] = new JsonArray(new JsonObject
                    {
                        ["amount"] = valorTexto,
                        ["payment_method"] = new JsonObject { ["id"] = "pix", ["type"] = "bank_transfer" },
                        ["expiration_time"] = $"PT{Math.Max(30, minutosValidade)}M"
                    })
                }
            };

            var r = await EnviarAsync(HttpMethod.Post, "/v1/orders", token, corpo, chaveIdempotencia, ct);
            var id = Texto(r, "id") ?? throw new ErroMercadoPago(502, "O Mercado Pago não devolveu a cobrança Pix.");

            // A criação pode ser assíncrona (status "processing" ainda sem o QR): consulta de novo por alguns segundos
            for (int tentativa = 0; tentativa < 5 && MetodoDoPrimeiroPagamento(r)?["qr_code"] == null; tentativa++)
            {
                await Task.Delay(1000, ct);
                r = await EnviarAsync(HttpMethod.Get, $"/v1/orders/{Uri.EscapeDataString(id)}", token, null, null, ct);
            }
            var metodo = MetodoDoPrimeiroPagamento(r);
            var copia = metodo?["qr_code"]?.ToString() ?? throw new ErroMercadoPago(502, "O Mercado Pago não devolveu o código Pix.");
            var b64 = metodo?["qr_code_base64"]?.ToString();
            if (b64 != null && b64.Contains(',')) b64 = b64[(b64.IndexOf(',') + 1)..];
            return (id, copia, b64, metodo?["ticket_url"]?.ToString());
        }

        private static JsonNode? MetodoDoPrimeiroPagamento(JsonNode? order) =>
            order?["transactions"]?["payments"]?.AsArray().FirstOrDefault()?["payment_method"];

        // ------------------------------------------------------------------ Link de pagamento (Checkout Pro)

        public async Task<(string Id, string Link)> CriarLinkAsync(
            string token, decimal valor, string titulo, string referencia, string? notificationUrl,
            int parcelasMaximas, DateTime expiraEm, string? urlRetorno, CancellationToken ct)
        {
            var corpo = new JsonObject
            {
                ["items"] = new JsonArray(new JsonObject
                {
                    ["id"] = referencia,
                    ["title"] = Corta(titulo, 250),
                    ["quantity"] = 1,
                    ["unit_price"] = Math.Round(valor, 2),
                    ["currency_id"] = "BRL"
                }),
                ["external_reference"] = referencia,
                ["payment_methods"] = new JsonObject
                {
                    ["installments"] = Math.Clamp(parcelasMaximas, 1, 12),
                    ["default_installments"] = 1,
                    ["excluded_payment_types"] = new JsonArray(new JsonObject { ["id"] = "ticket" })
                },
                ["expires"] = true,
                ["expiration_date_from"] = DataMp(DateTime.UtcNow.AddMinutes(-5)),
                ["expiration_date_to"] = DataMp(expiraEm),
            };
            if (notificationUrl != null) corpo["notification_url"] = notificationUrl;
            if (urlRetorno != null)
                corpo["back_urls"] = new JsonObject { ["success"] = urlRetorno, ["pending"] = urlRetorno, ["failure"] = urlRetorno };

            var r = await EnviarAsync(HttpMethod.Post, "/checkout/preferences", token, corpo, null, ct);
            return (Texto(r, "id")!, Texto(r, "init_point") ?? throw new ErroMercadoPago(502, "O Mercado Pago não devolveu o link de pagamento."));
        }

        /// <summary>Procura um pagamento pela referência (usado no link, que só gera payment quando o cliente paga).</summary>
        public async Task<SituacaoPagamento?> BuscarPagamentoPorReferenciaAsync(string token, string referencia, CancellationToken ct)
        {
            var r = await EnviarAsync(HttpMethod.Get,
                $"/v1/payments/search?external_reference={Uri.EscapeDataString(referencia)}&sort=date_created&criteria=desc&limit=10",
                token, null, null, ct);
            var resultados = r?["results"]?.AsArray();
            if (resultados == null || resultados.Count == 0) return null;
            // Prioriza um aprovado; senão o mais recente
            var escolhido = resultados.FirstOrDefault(p => p?["status"]?.GetValue<string>() is "approved" or "authorized") ?? resultados[0];
            return MapearPagamento(escolhido);
        }

        public async Task<SituacaoPagamento> ConsultarPagamentoAsync(string token, string pagamentoId, CancellationToken ct)
        {
            var r = await EnviarAsync(HttpMethod.Get, $"/v1/payments/{Uri.EscapeDataString(pagamentoId)}", token, null, null, ct);
            return MapearPagamento(r);
        }

        public Task CancelarPagamentoAsync(string token, string pagamentoId, CancellationToken ct) =>
            EnviarAsync(HttpMethod.Put, $"/v1/payments/{Uri.EscapeDataString(pagamentoId)}", token, new { status = "cancelled" }, null, ct);

        public Task EstornarPagamentoAsync(string token, string pagamentoId, string chave, CancellationToken ct) =>
            EnviarAsync(HttpMethod.Post, $"/v1/payments/{Uri.EscapeDataString(pagamentoId)}/refunds", token, new { }, chave, ct);

        // ------------------------------------------------------------------ Maquininha Point (Orders API)

        public async Task<List<TerminalPoint>> ListarTerminaisAsync(string token, CancellationToken ct)
        {
            var r = await EnviarAsync(HttpMethod.Get, "/terminals/v1/list?limit=50", token, null, null, ct);
            return (r?["data"]?["terminals"]?.AsArray() ?? new JsonArray())
                .Select(t => new TerminalPoint(t?["id"]?.GetValue<string>() ?? "", t?["operating_mode"]?.GetValue<string>()))
                .Where(t => t.Id != "").ToList();
        }

        /// <summary>Coloca o terminal em modo PDV (necessário para receber cobranças enviadas pelo sistema).</summary>
        public Task AtivarModoPdvAsync(string token, string terminalId, CancellationToken ct) =>
            EnviarAsync(HttpMethod.Patch, "/terminals/v1/setup", token,
                new { terminals = new[] { new { id = terminalId, operating_mode = "PDV" } } }, null, ct);

        public async Task<string> CriarCobrancaMaquininhaAsync(
            string token, string terminalId, decimal valor, string descricao, string referencia, string chave, CancellationToken ct)
        {
            var corpo = new JsonObject
            {
                ["type"] = "point",
                ["external_reference"] = referencia,
                ["expiration_time"] = "PT15M",
                ["description"] = Corta(descricao, 150),
                ["transactions"] = new JsonObject
                {
                    ["payments"] = new JsonArray(new JsonObject { ["amount"] = Math.Round(valor, 2).ToString("0.00", CultureInfo.InvariantCulture) })
                },
                ["config"] = new JsonObject
                {
                    ["point"] = new JsonObject { ["terminal_id"] = terminalId, ["print_on_terminal"] = "no_ticket" }
                }
            };
            var r = await EnviarAsync(HttpMethod.Post, "/v1/orders", token, corpo, chave, ct);
            return Texto(r, "id") ?? throw new ErroMercadoPago(502, "O Mercado Pago não devolveu a cobrança da maquininha.");
        }

        /// <summary>Consulta uma order (Pix online ou maquininha Point) e normaliza o status para o RETSYS.</summary>
        public async Task<SituacaoPagamento> ConsultarOrderAsync(string token, string orderId, CancellationToken ct)
        {
            var r = await EnviarAsync(HttpMethod.Get, $"/v1/orders/{Uri.EscapeDataString(orderId)}", token, null, null, ct);
            return MapearOrder(r);
        }

        public static SituacaoPagamento MapearOrder(JsonNode? r)
        {
            var pag = r?["transactions"]?["payments"]?.AsArray().FirstOrDefault();
            var status = r?["status"]?.ToString();
            var detalhe = r?["status_detail"]?.ToString() ?? pag?["status_detail"]?.ToString();
            var mapa = status switch
            {
                "processed" => "APROVADA",
                "refunded" or "charged_back" => "ESTORNADA",
                "canceled" or "failed" when detalhe == "expired" => "EXPIRADA",
                "expired" => "EXPIRADA",
                "canceled" => "CANCELADA",
                "failed" => "RECUSADA",
                _ => "PENDENTE" // created, processing, at_terminal, action_required
            };
            var metodo = pag?["payment_method"];
            var textoPago = pag?["paid_amount"]?.ToString() ?? r?["total_paid_amount"]?.ToString() ?? pag?["amount"]?.ToString();
            decimal? pago = decimal.TryParse(textoPago, NumberStyles.Any, CultureInfo.InvariantCulture, out var v) ? v : null;
            DateTime? atualizado = DateTime.TryParse(r?["last_updated_date"]?.ToString(), CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal, out var d)
                ? DateTime.SpecifyKind(d, DateTimeKind.Utc) : null;
            // Pix: o comprovante é o end-to-end id (E2E); maquininha: referência do pagamento na adquirente
            var nsu = metodo?["e2e_id"]?.ToString() ?? pag?["reference_id"]?.ToString();
            return new SituacaoPagamento(mapa, status, detalhe, r?["external_reference"]?.ToString(),
                pag?["reference_id"]?.ToString() ?? pag?["id"]?.ToString(), metodo?["type"]?.ToString(), metodo?["id"]?.ToString(),
                (int?)NumeroNo(metodo?["installments"]), pag?["authorization_code"]?.ToString(), nsu, pag?["card"]?["last_digits"]?.ToString(),
                mapa == "APROVADA" ? pago : null, mapa == "APROVADA" ? atualizado ?? DateTime.UtcNow : null);
        }

        /// <summary>Cancela uma order pendente. Na maquininha, permite cancelar mesmo já enviada ao terminal.</summary>
        public Task CancelarOrderAsync(string token, string orderId, string chave, bool maquininha, CancellationToken ct) =>
            EnviarAsync(HttpMethod.Post, $"/v1/orders/{Uri.EscapeDataString(orderId)}/cancel", token, null, chave, ct,
                maquininha ? new Dictionary<string, string> { ["x-allow-cancelable-status"] = "at_terminal" } : null);

        /// <summary>Estorno total de uma order (Pix online ou maquininha).</summary>
        public Task EstornarOrderAsync(string token, string orderId, string chave, CancellationToken ct) =>
            EnviarAsync(HttpMethod.Post, $"/v1/orders/{Uri.EscapeDataString(orderId)}/refund", token, null, chave, ct);

        // ------------------------------------------------------------------ Webhook

        /// <summary>
        /// Valida o header x-signature (HMAC-SHA256 do manifest "id:{data.id};request-id:{x-request-id};ts:{ts};"
        /// com a assinatura secreta do webhook), igual ao WebhookSignatureValidator do SDK oficial.
        /// </summary>
        public static bool AssinaturaValida(string? xSignature, string? xRequestId, string? dataId, string secret)
        {
            if (string.IsNullOrWhiteSpace(xSignature)) return false;
            string? ts = null, v1 = null;
            foreach (var parte in xSignature.Split(','))
            {
                var kv = parte.Split('=', 2);
                if (kv.Length != 2) continue;
                var k = kv[0].Trim().ToLowerInvariant();
                if (k == "ts") ts = kv[1].Trim();
                else if (k == "v1") v1 = kv[1].Trim();
            }
            if (ts == null || v1 == null) return false;

            bool Confere(string? id)
            {
                var manifest = new StringBuilder();
                if (!string.IsNullOrEmpty(id)) manifest.Append($"id:{id};");
                if (!string.IsNullOrEmpty(xRequestId)) manifest.Append($"request-id:{xRequestId};");
                manifest.Append($"ts:{ts};");
                var hash = Convert.ToHexString(HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes(manifest.ToString()))).ToLowerInvariant();
                return CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(hash), Encoding.ASCII.GetBytes(v1.ToLowerInvariant()));
            }
            // A doc pede id em minúsculo para ids alfanuméricos; o SDK usa como recebido — aceita os dois
            return Confere(dataId) || (dataId != null && Confere(dataId.ToLowerInvariant()));
        }

        // ------------------------------------------------------------------ utilitários

        private static SituacaoPagamento MapearPagamento(JsonNode? p)
        {
            var status = p?["status"]?.GetValue<string>();
            var mapa = status switch
            {
                "approved" or "authorized" => "APROVADA",
                "rejected" => "RECUSADA",
                "cancelled" => "CANCELADA",
                "refunded" or "charged_back" => "ESTORNADA",
                _ => "PENDENTE" // pending, in_process, in_mediation
            };
            DateTime? aprovado = DateTime.TryParse(p?["date_approved"]?.ToString(), CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal, out var d) ? DateTime.SpecifyKind(d, DateTimeKind.Utc) : null;
            var td = p?["transaction_details"];
            return new SituacaoPagamento(mapa, status, p?["status_detail"]?.ToString(), p?["external_reference"]?.ToString(),
                p?["id"]?.ToString(), p?["payment_type_id"]?.ToString(), p?["payment_method_id"]?.ToString(),
                (int?)NumeroNo(p?["installments"]), p?["authorization_code"]?.ToString(),
                td?["acquirer_reference"]?.ToString() ?? td?["payment_method_reference_id"]?.ToString(),
                p?["card"]?["last_four_digits"]?.ToString(),
                mapa == "APROVADA" ? (decimal?)NumeroNo(td?["total_paid_amount"]) ?? (decimal?)NumeroNo(p?["transaction_amount"]) : null,
                mapa == "APROVADA" ? aprovado ?? DateTime.UtcNow : null);
        }

        private static JsonObject PagadorJson(string email, string? cpf)
        {
            var pagador = new JsonObject { ["email"] = email };
            var digitos = new string((cpf ?? "").Where(char.IsDigit).ToArray());
            if (digitos.Length == 11) pagador["identification"] = new JsonObject { ["type"] = "CPF", ["number"] = digitos };
            return pagador;
        }

        private async Task<JsonNode?> EnviarAsync(HttpMethod metodo, string caminho, string? token, object? corpo, string? idempotencia,
            CancellationToken ct, Dictionary<string, string>? extras = null)
        {
            using var req = new HttpRequestMessage(metodo, _opcoes.ApiUrl + caminho);
            if (token != null) req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            if (idempotencia != null) req.Headers.Add("X-Idempotency-Key", idempotencia);
            if (extras != null) foreach (var (k, v) in extras) req.Headers.TryAddWithoutValidation(k, v);
            if (corpo != null)
            {
                var json = corpo is JsonNode n ? n.ToJsonString() : JsonSerializer.Serialize(corpo, Json);
                req.Content = new StringContent(json, Encoding.UTF8, "application/json");
            }

            using var resp = await _http.CreateClient(NomeHttpClient).SendAsync(req, ct);
            var texto = await resp.Content.ReadAsStringAsync(ct);
            if (!resp.IsSuccessStatusCode)
            {
                string msg = texto;
                try
                {
                    var e = JsonNode.Parse(texto);
                    msg = e?["message"]?.ToString() ?? e?["error_description"]?.ToString() ?? e?["error"]?.ToString() ?? texto;
                }
                catch { /* corpo não-JSON */ }
                if (msg.Length > 300) msg = msg[..300];
                throw new ErroMercadoPago((int)resp.StatusCode, $"Mercado Pago ({(int)resp.StatusCode}): {msg}");
            }
            return string.IsNullOrWhiteSpace(texto) ? null : JsonNode.Parse(texto);
        }

        private static string? Texto(JsonNode? n, string campo) => n?[campo]?.ToString();
        private static double? Numero(JsonNode? n, string campo) => NumeroNo(n?[campo]);
        private static double? NumeroNo(JsonNode? n) =>
            n != null && double.TryParse(n.ToString(), NumberStyles.Any, CultureInfo.InvariantCulture, out var d) ? d : null;
        private static string Corta(string s, int max) => s.Length > max ? s[..max] : s;
        private static string DataMp(DateTime utc) =>
            TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), WhatsApp.WhatsAppWorker.FusoBrasil)
                .ToString("yyyy-MM-dd'T'HH:mm:ss.fff", CultureInfo.InvariantCulture) + "-03:00";
        private static string Base64Url(byte[] b) => Convert.ToBase64String(b).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    }
}
