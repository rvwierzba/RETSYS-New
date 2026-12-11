
using RETSYS.Domain.Entities;

namespace RETSYS.Web.Services.WhatsApp
{
    public sealed record ResultadoEnvioWhatsApp(bool Sucesso, string? Erro, bool Definitivo = false);

    /// <summary>
    /// Envia uma mensagem de texto pelo provedor configurado na ótica (ConfiguracaoLoja.WhatsappProvedor).
    ///
    ///  EVOLUTION → POST {url}/message/sendText/{instancia}   header apikey   body { number, text }   (Evolution API v2)
    ///  ZAPI      → POST {url|https://api.z-api.io}/instances/{instancia}/token/{token}/send-text
    ///              header Client-Token (opcional)              body { phone, message }
    ///  WEBHOOK   → POST {url}  header Authorization: Bearer {token} (opcional)
    ///              body { tipo, otica, telefone, mensagem, mensagemId }  (n8n, Make, gateway próprio)
    ///  MANUAL    → não envia (somente os botões que abrem o WhatsApp Web).
    /// </summary>
    public class ServicoEnvioWhatsApp
    {
        public const string NomeHttpClient = "whatsapp";
        private readonly IHttpClientFactory _http;
        private readonly ILogger<ServicoEnvioWhatsApp> _log;

        public ServicoEnvioWhatsApp(IHttpClientFactory http, ILogger<ServicoEnvioWhatsApp> log)
        {
            _http = http;
            _log = log;
        }

        /// <summary>Retorna a lista de pendências de configuração (vazia = pronto para enviar).</summary>
        public static List<string> ValidarConfiguracao(ConfiguracaoLoja cfg)
        {
            var erros = new List<string>();
            switch (cfg.WhatsappProvedor)
            {
                case ProvedoresWhatsapp.Evolution:
                    if (!UrlValida(cfg.WhatsappApiUrl)) erros.Add("Informe a URL da Evolution API (https://...).");
                    if (string.IsNullOrWhiteSpace(cfg.WhatsappInstancia)) erros.Add("Informe o nome da instância.");
                    if (string.IsNullOrWhiteSpace(cfg.WhatsappApiToken)) erros.Add("Informe a API key.");
                    break;
                case ProvedoresWhatsapp.ZApi:
                    if (string.IsNullOrWhiteSpace(cfg.WhatsappInstancia)) erros.Add("Informe o ID da instância Z-API.");
                    if (string.IsNullOrWhiteSpace(cfg.WhatsappApiToken)) erros.Add("Informe o token da instância Z-API.");
                    if (!string.IsNullOrWhiteSpace(cfg.WhatsappApiUrl) && !UrlValida(cfg.WhatsappApiUrl)) erros.Add("URL da Z-API inválida.");
                    break;
                case ProvedoresWhatsapp.Webhook:
                    if (!UrlValida(cfg.WhatsappApiUrl)) erros.Add("Informe a URL do webhook (https://...).");
                    break;
                case ProvedoresWhatsapp.Manual:
                    break;
                default:
                    erros.Add("Provedor de WhatsApp desconhecido.");
                    break;
            }
            return erros;
        }

        private static bool UrlValida(string? url) =>
            Uri.TryCreate(url, UriKind.Absolute, out var u) && (u.Scheme == Uri.UriSchemeHttps || u.Scheme == Uri.UriSchemeHttp);

        public async Task<ResultadoEnvioWhatsApp> EnviarAsync(ConfiguracaoLoja cfg, string telefone, string texto, string tipo, Guid mensagemId, CancellationToken ct = default)
        {
            if (cfg.WhatsappProvedor == ProvedoresWhatsapp.Manual)
                return new(false, "Envio automático desativado (provedor MANUAL).", Definitivo: true);

            var pendencias = ValidarConfiguracao(cfg);
            if (pendencias.Count > 0)
                return new(false, string.Join(" ", pendencias), Definitivo: true);

            if (string.IsNullOrWhiteSpace(telefone))
                return new(false, "Cliente sem telefone válido (DDD + número).", Definitivo: true);

            if (string.IsNullOrWhiteSpace(texto))
                return new(false, "Mensagem vazia.", Definitivo: true);

            try
            {
                using var requisicao = MontarRequisicao(cfg, telefone, texto, tipo, mensagemId);
                var cliente = _http.CreateClient(NomeHttpClient);
                using var resposta = await cliente.SendAsync(requisicao, ct);
                if (resposta.IsSuccessStatusCode) return new(true, null);

                var corpo = await resposta.Content.ReadAsStringAsync(ct);
                if (corpo.Length > 500) corpo = corpo[..500];
                // 4xx (exceto 408/429) = configuração/número inválido: não adianta repetir
                int codigo = (int)resposta.StatusCode;
                bool definitivo = codigo is >= 400 and < 500 and not 408 and not 429;
                return new(false, $"HTTP {codigo}: {corpo}", definitivo);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                _log.LogWarning(ex, "Falha de rede ao enviar WhatsApp ({Provedor})", cfg.WhatsappProvedor);
                return new(false, $"Falha de comunicação com o provedor: {ex.Message}");
            }
        }

        /// <summary>JSON com Content-Length explícito (JsonContent usa chunked, recusado por alguns gateways).</summary>
        private static StringContent Json(object corpo) =>
            new(System.Text.Json.JsonSerializer.Serialize(corpo), System.Text.Encoding.UTF8, "application/json");

        private static HttpRequestMessage MontarRequisicao(ConfiguracaoLoja cfg, string telefone, string texto, string tipo, Guid mensagemId)
        {
            switch (cfg.WhatsappProvedor)
            {
                case ProvedoresWhatsapp.Evolution:
                {
                    var url = $"{cfg.WhatsappApiUrl!.TrimEnd('/')}/message/sendText/{Uri.EscapeDataString(cfg.WhatsappInstancia!.Trim())}";
                    var req = new HttpRequestMessage(HttpMethod.Post, url) { Content = Json(new { number = telefone, text = texto }) };
                    req.Headers.Add("apikey", cfg.WhatsappApiToken!.Trim());
                    return req;
                }
                case ProvedoresWhatsapp.ZApi:
                {
                    var baseUrl = string.IsNullOrWhiteSpace(cfg.WhatsappApiUrl) ? "https://api.z-api.io" : cfg.WhatsappApiUrl.TrimEnd('/');
                    var url = $"{baseUrl}/instances/{Uri.EscapeDataString(cfg.WhatsappInstancia!.Trim())}/token/{Uri.EscapeDataString(cfg.WhatsappApiToken!.Trim())}/send-text";
                    var req = new HttpRequestMessage(HttpMethod.Post, url) { Content = Json(new { phone = telefone, message = texto }) };
                    if (!string.IsNullOrWhiteSpace(cfg.WhatsappClientToken)) req.Headers.Add("Client-Token", cfg.WhatsappClientToken.Trim());
                    return req;
                }
                default: // WEBHOOK
                {
                    var req = new HttpRequestMessage(HttpMethod.Post, cfg.WhatsappApiUrl!.Trim())
                    {
                        Content = Json(new { tipo, otica = cfg.NomeLoja, telefone, mensagem = texto, mensagemId })
                    };
                    if (!string.IsNullOrWhiteSpace(cfg.WhatsappApiToken))
                        req.Headers.TryAddWithoutValidation("Authorization", $"Bearer {cfg.WhatsappApiToken.Trim()}");
                    return req;
                }
            }
        }
    }
}
