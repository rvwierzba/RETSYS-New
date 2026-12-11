using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using QRCoder;
using RETSYS.Domain.Entities;
using RETSYS.Infrastructure.Data;
using RETSYS.Infrastructure.Pagamentos;

namespace RETSYS.Web.Services.Pagamentos
{
    public sealed class ErroCobranca : Exception
    {
        public ErroCobranca(string mensagem) : base(mensagem) { }
    }

    /// <summary>Pedido de cobrança vindo das telas (OS, carnê, caixa, entrega, venda balcão).</summary>
    public sealed record PedidoCobranca(string Alvo, string Meio, Guid? OrdemServicoId, Guid? ParcelaId, decimal? Valor, string? Descricao);

    /// <summary>
    /// Orquestra as cobranças eletrônicas de uma ótica (ver docs/pagamentos.md):
    ///  - Mercado Pago (conta da própria ótica): Pix na tela, link de pagamento e maquininha Point;
    ///  - Pix pela chave da loja (BR Code): gratuito, confirmação manual.
    /// Quando uma cobrança é aprovada, o recebimento é lançado UMA única vez (RegistroRecebimento),
    /// não importa se a confirmação veio pelo webhook, pela consulta automática ou pela tela.
    /// </summary>
    public sealed class ServicoCobrancas
    {
        public const string PropositoTokens = "RETSYS.MercadoPago.Tokens.v1";
        private static readonly TimeSpan ValidadePix = TimeSpan.FromMinutes(30);
        private static readonly TimeSpan ValidadeLink = TimeSpan.FromDays(3);
        private static readonly TimeSpan ValidadeMaquininha = TimeSpan.FromMinutes(15);

        private readonly ApplicationDbContext _db;
        private readonly ClienteMercadoPago _mp;
        private readonly IDataProtector _protetor;
        private readonly ILogger<ServicoCobrancas> _log;

        public ServicoCobrancas(ApplicationDbContext db, ClienteMercadoPago mp, IDataProtectionProvider dp, ILogger<ServicoCobrancas> log)
        {
            _db = db;
            _mp = mp;
            _protetor = dp.CreateProtector(PropositoTokens);
            _log = log;
        }

        public static string Referencia(Guid cobrancaId) => $"RETSYS-{cobrancaId:N}";

        public static Guid? IdDaReferencia(string? referencia) =>
            referencia != null && referencia.StartsWith("RETSYS-") && Guid.TryParse(referencia[7..], out var id) ? id : null;

        // ================================================================== tokens da ótica

        public string Cifrar(string texto) => _protetor.Protect(texto);
        public string? Decifrar(string? cifrado)
        {
            if (string.IsNullOrWhiteSpace(cifrado)) return null;
            try { return _protetor.Unprotect(cifrado); }
            catch (Exception ex)
            {
                _log.LogWarning(ex, "[Pagamentos] Token do Mercado Pago não pôde ser decifrado (chaves de criptografia trocadas?)");
                return null;
            }
        }

        /// <summary>Access token válido da ótica; renova pelo refresh token quando faltar menos de 1 dia.</summary>
        public async Task<string> TokenDaOticaAsync(ConfiguracaoLoja cfg, CancellationToken ct)
        {
            if (!cfg.MercadoPagoConectado) throw new ErroCobranca("A conta Mercado Pago desta ótica não está conectada.");
            var token = Decifrar(cfg.MercadoPagoAccessToken)
                ?? throw new ErroCobranca("A conexão com o Mercado Pago precisa ser refeita em Configurações.");

            if (cfg.MercadoPagoModoConexao == "OAUTH" && cfg.MercadoPagoTokenExpiraEm.HasValue
                && cfg.MercadoPagoTokenExpiraEm.Value < DateTime.UtcNow.AddDays(1))
            {
                await RenovarTokenAsync(cfg, ct);
                token = Decifrar(cfg.MercadoPagoAccessToken)!;
            }
            return token;
        }

        public async Task RenovarTokenAsync(ConfiguracaoLoja cfg, CancellationToken ct)
        {
            var refresh = Decifrar(cfg.MercadoPagoRefreshToken);
            if (refresh == null || !_mp.Opcoes.OAuthConfigurado)
                throw new ErroCobranca("Não foi possível renovar a conexão com o Mercado Pago. Conecte a conta novamente.");
            var novo = await _mp.RenovarAsync(refresh, ct);
            SalvarToken(cfg, novo, "OAUTH");
            await _db.SaveChangesAsync(ct);
        }

        public void SalvarToken(ConfiguracaoLoja cfg, TokenMercadoPago token, string modo)
        {
            cfg.MercadoPagoAccessToken = Cifrar(token.AccessToken);
            cfg.MercadoPagoRefreshToken = token.RefreshToken != null ? Cifrar(token.RefreshToken) : null;
            cfg.MercadoPagoTokenExpiraEm = modo == "OAUTH" ? DateTime.UtcNow.AddSeconds(token.ExpiraEmSegundos) : null;
            cfg.MercadoPagoModoConexao = modo;
            cfg.MercadoPagoConectado = true;
            cfg.MercadoPagoModoTeste = !token.LiveMode;
            if (!string.IsNullOrWhiteSpace(token.UserId)) cfg.MercadoPagoUserId = token.UserId;
        }

        public static void Desconectar(ConfiguracaoLoja cfg)
        {
            cfg.MercadoPagoConectado = false;
            cfg.MercadoPagoAccessToken = null;
            cfg.MercadoPagoRefreshToken = null;
            cfg.MercadoPagoTokenExpiraEm = null;
            cfg.MercadoPagoModoConexao = null;
            cfg.MercadoPagoUserId = null;
            cfg.MercadoPagoContaNome = null;
            cfg.MercadoPagoTerminalId = null;
            cfg.MercadoPagoTerminalNome = null;
            cfg.MercadoPagoConectadoEm = null;
        }

        // ================================================================== meios disponíveis

        public static object MeiosDisponiveis(ConfiguracaoLoja? cfg) => new
        {
            mercadoPago = cfg?.MercadoPagoConectado == true,
            pix = cfg?.MercadoPagoConectado == true || !string.IsNullOrWhiteSpace(cfg?.PixChave),
            pixAutomatico = cfg?.MercadoPagoConectado == true,
            link = cfg?.MercadoPagoConectado == true,
            maquininha = cfg?.MercadoPagoConectado == true && !string.IsNullOrWhiteSpace(cfg?.MercadoPagoTerminalId),
            terminalNome = cfg?.MercadoPagoTerminalNome,
            modoTeste = cfg?.MercadoPagoModoTeste == true,
        };

        // ================================================================== criação

        public async Task<CobrancaPagamento> CriarAsync(Guid oticaId, Guid? usuarioId, PedidoCobranca pedido, string urlBase, CancellationToken ct)
        {
            var cfg = await _db.ConfiguracoesLoja.FirstOrDefaultAsync(c => c.OticaId == oticaId, ct)
                ?? throw new ErroCobranca("Configure a loja antes de gerar cobranças (Configurações da loja).");

            var meio = (pedido.Meio ?? "").ToUpperInvariant();
            var alvo = (pedido.Alvo ?? "").ToUpperInvariant();
            if (meio is not (MeiosCobranca.Pix or MeiosCobranca.Link or MeiosCobranca.Maquininha)) throw new ErroCobranca("Forma de cobrança inválida.");

            var cobranca = new CobrancaPagamento { OticaId = oticaId, Alvo = alvo, Meio = meio, CriadoPorId = usuarioId };
            Cliente? cliente = null;

            switch (alvo)
            {
                case AlvosCobranca.Parcela:
                {
                    var parcela = await _db.ParcelasPagamento.Include(p => p.OrdemServico).ThenInclude(o => o.Cliente)
                        .FirstOrDefaultAsync(p => p.Id == pedido.ParcelaId && p.OrdemServico.OticaId == oticaId, ct)
                        ?? throw new ErroCobranca("Parcela não encontrada.");
                    if (parcela.DataPagamento.HasValue) throw new ErroCobranca("Esta parcela já está paga.");
                    cobranca.ParcelaId = parcela.Id;
                    cobranca.OrdemServicoId = parcela.OrdemServicoId;
                    cobranca.Valor = parcela.Valor;
                    cobranca.Descricao = $"Parcela {parcela.NumeroParcela} da OS {parcela.OrdemServico.NumeroOS}";
                    cliente = parcela.OrdemServico.Cliente;
                    break;
                }
                case AlvosCobranca.SaldoOs:
                {
                    var os = await _db.OrdensServico.Include(o => o.Financeiro).Include(o => o.Cliente)
                        .FirstOrDefaultAsync(o => o.Id == pedido.OrdemServicoId && o.OticaId == oticaId && o.Ativo, ct)
                        ?? throw new ErroCobranca("OS não encontrada.");
                    if ((os.Financeiro?.ValorRestante ?? 0m) <= 0) throw new ErroCobranca("Esta OS não tem saldo a receber.");
                    cobranca.OrdemServicoId = os.Id;
                    cobranca.Valor = os.Financeiro!.ValorRestante;
                    cobranca.Descricao = $"Saldo da OS {os.NumeroOS}";
                    cliente = os.Cliente;
                    break;
                }
                case AlvosCobranca.Avulsa:
                    cobranca.Valor = Math.Round(pedido.Valor ?? 0m, 2);
                    if (cobranca.Valor <= 0) throw new ErroCobranca("Informe o valor da cobrança.");
                    cobranca.Descricao = string.IsNullOrWhiteSpace(pedido.Descricao) ? "Venda no balcão" : pedido.Descricao.Trim();
                    break;
                default:
                    throw new ErroCobranca("Tipo de cobrança inválido.");
            }

            // Reaproveita uma cobrança igual ainda válida (evita QR/links duplicados por clique repetido)
            if (alvo != AlvosCobranca.Avulsa)
            {
                var existente = await _db.CobrancasPagamento.FirstOrDefaultAsync(c => c.OticaId == oticaId
                    && c.Status == StatusCobranca.Pendente && c.Meio == meio && c.Alvo == alvo
                    && c.ParcelaId == cobranca.ParcelaId && c.OrdemServicoId == cobranca.OrdemServicoId
                    && c.Valor == cobranca.Valor && (c.ExpiraEm == null || c.ExpiraEm > DateTime.UtcNow.AddMinutes(2)), ct);
                if (existente != null) return existente;
            }

            var referencia = Referencia(cobranca.Id);
            var notificacao = UrlNotificacao(oticaId, urlBase);

            if (meio == MeiosCobranca.Pix && !cfg.MercadoPagoConectado)
            {
                // Pix pela chave da loja: gratuito, sem intermediário, confirmação manual
                if (string.IsNullOrWhiteSpace(cfg.PixChave))
                    throw new ErroCobranca("Cadastre a chave Pix da loja ou conecte o Mercado Pago em Configurações.");
                cobranca.Provedor = ProvedoresPagamento.PixChave;
                cobranca.PixCopiaECola = PixBrCode.Gerar(cfg.PixChave, cfg.PixNomeRecebedor ?? cfg.NomeLoja, cfg.PixCidade ?? "BRASIL",
                    cobranca.Valor, cobranca.Id.ToString("N")[..20], cobranca.Descricao);
                cobranca.QrCodeBase64 = QrPng(cobranca.PixCopiaECola);
            }
            else
            {
                var token = await TokenDaOticaAsync(cfg, ct);
                cobranca.Provedor = ProvedoresPagamento.MercadoPago;
                switch (meio)
                {
                    case MeiosCobranca.Pix:
                    {
                        cobranca.ExpiraEm = DateTime.UtcNow.Add(ValidadePix);
                        var email = EmailValido(cliente?.Email) ? cliente!.Email!.Trim() : "pagamentos@wo-retsys.tech";
                        // Pix pela API de Orders (a de Payments está sendo descontinuada pelo Mercado Pago)
                        var pix = await _mp.CriarPixAsync(token, cobranca.Valor, cobranca.Descricao, referencia, email, cliente?.Nome,
                            (int)ValidadePix.TotalMinutes, cobranca.Id.ToString(), ct);
                        cobranca.GatewayId = pix.Id;
                        cobranca.PixCopiaECola = pix.CopiaECola;
                        cobranca.QrCodeBase64 = pix.QrBase64 ?? QrPng(pix.CopiaECola);
                        break;
                    }
                    case MeiosCobranca.Link:
                    {
                        cobranca.ExpiraEm = DateTime.UtcNow.Add(ValidadeLink);
                        var link = await _mp.CriarLinkAsync(token, cobranca.Valor, $"{cfg.NomeLoja} - {cobranca.Descricao}", referencia,
                            notificacao, cfg.MercadoPagoParcelasMaximas, cobranca.ExpiraEm.Value, UrlRetorno(urlBase), ct);
                        cobranca.GatewayId = link.Id;
                        cobranca.LinkPagamento = link.Link;
                        cobranca.QrCodeBase64 = QrPng(link.Link);
                        break;
                    }
                    case MeiosCobranca.Maquininha:
                    {
                        if (string.IsNullOrWhiteSpace(cfg.MercadoPagoTerminalId))
                            throw new ErroCobranca("Nenhuma maquininha Point vinculada. Escolha uma em Configurações.");
                        cobranca.ExpiraEm = DateTime.UtcNow.Add(ValidadeMaquininha);
                        cobranca.TerminalId = cfg.MercadoPagoTerminalId;
                        cobranca.GatewayId = await _mp.CriarCobrancaMaquininhaAsync(token, cfg.MercadoPagoTerminalId, cobranca.Valor,
                            cobranca.Descricao, referencia, cobranca.Id.ToString(), ct);
                        break;
                    }
                }
            }

            _db.CobrancasPagamento.Add(cobranca);
            await _db.SaveChangesAsync(ct);
            return cobranca;
        }

        // ================================================================== atualização / baixa

        /// <summary>Consulta o provedor e, se aprovada, lança o recebimento (uma única vez).</summary>
        public async Task<CobrancaPagamento> AtualizarAsync(CobrancaPagamento c, CancellationToken ct)
        {
            if (c.Provedor != ProvedoresPagamento.MercadoPago || c.Status != StatusCobranca.Pendente) return c;
            var cfg = await _db.ConfiguracoesLoja.FirstOrDefaultAsync(x => x.OticaId == c.OticaId, ct);
            if (cfg == null || !cfg.MercadoPagoConectado) return c;

            try
            {
                var token = await TokenDaOticaAsync(cfg, ct);
                SituacaoPagamento? s = c.Meio switch
                {
                    MeiosCobranca.Pix => EhOrder(c.GatewayId)
                        ? await _mp.ConsultarOrderAsync(token, c.GatewayId!, ct)
                        : await _mp.ConsultarPagamentoAsync(token, c.GatewayId!, ct), // Pix criado antes da migração para Orders
                    MeiosCobranca.Link => await _mp.BuscarPagamentoPorReferenciaAsync(token, Referencia(c.Id), ct),
                    MeiosCobranca.Maquininha => await _mp.ConsultarOrderAsync(token, c.GatewayId!, ct),
                    _ => null
                };
                await AplicarSituacaoAsync(c, s, ct);
            }
            catch (ErroMercadoPago ex)
            {
                c.UltimoErro = ex.Message;
                await _db.SaveChangesAsync(ct);
            }
            return c;
        }

        public async Task AplicarSituacaoAsync(CobrancaPagamento c, SituacaoPagamento? s, CancellationToken ct)
        {
            if (s == null)
            {
                // Link sem pagamento ainda: só expira pelo prazo
                if (c.ExpiraEm < DateTime.UtcNow) c.Status = StatusCobranca.Expirada;
                await _db.SaveChangesAsync(ct);
                return;
            }

            c.GatewayStatusDetalhe = s.Detalhe ?? s.StatusOriginal;
            if (!string.IsNullOrWhiteSpace(s.PagamentoId)) c.GatewayPagamentoId = s.PagamentoId;

            if (s.StatusRetsys == StatusCobranca.Aprovada)
            {
                c.TipoPagamento = s.TipoPagamento;
                c.Bandeira = s.Bandeira;
                c.Parcelas = s.Parcelas;
                c.CodigoAutorizacao = s.CodigoAutorizacao;
                c.Nsu = s.Nsu;
                c.UltimosDigitos = s.UltimosDigitos;
                c.ValorPago = s.ValorPago ?? c.Valor;
                c.AprovadaEm = s.AprovadoEm ?? DateTime.UtcNow;
                c.Status = StatusCobranca.Aprovada;
                c.UltimoErro = null;
                await _db.SaveChangesAsync(ct);
                await AplicarBaixaAsync(c, ct);
                return;
            }

            if (s.StatusRetsys != StatusCobranca.Pendente) c.Status = s.StatusRetsys;
            else if (c.ExpiraEm < DateTime.UtcNow.AddMinutes(-5) && c.Meio != MeiosCobranca.Link) c.Status = StatusCobranca.Expirada;
            await _db.SaveChangesAsync(ct);
        }

        /// <summary>Lança o recebimento na parcela / OS. Protegido contra execução dupla (webhook + consulta).</summary>
        public async Task AplicarBaixaAsync(CobrancaPagamento c, CancellationToken ct)
        {
            if (c.Status != StatusCobranca.Aprovada || c.BaixaAplicada) return;

            await using var tx = await _db.Database.BeginTransactionAsync(ct);
            // "Reserva" a baixa no banco: só quem conseguir mudar false→true aplica o lançamento
            var reservou = await _db.CobrancasPagamento
                .Where(x => x.Id == c.Id && !x.BaixaAplicada)
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.BaixaAplicada, true), ct);
            if (reservou == 0) { await tx.RollbackAsync(ct); return; }
            c.BaixaAplicada = true;
            _db.Entry(c).Property(x => x.BaixaAplicada).IsModified = false;

            var (forma, metodo) = RegistroRecebimento.FormaDoTipo(c.TipoPagamento ?? (c.Meio == MeiosCobranca.Pix ? "pix" : null));
            var obs = $"Recebido via {(c.Provedor == ProvedoresPagamento.MercadoPago ? "Mercado Pago" : "Pix")} " +
                      $"({DescricaoMeio(c.Meio)}){(c.CodigoAutorizacao != null ? " aut. " + c.CodigoAutorizacao : "")}";

            if (c.Alvo == AlvosCobranca.Parcela && c.ParcelaId.HasValue)
            {
                var parcela = await _db.ParcelasPagamento.Include(p => p.OrdemServico).ThenInclude(o => o.Financeiro)
                    .FirstOrDefaultAsync(p => p.Id == c.ParcelaId, ct);
                if (parcela != null) RegistroRecebimento.QuitarParcela(parcela, parcela.OrdemServico, c.ValorPago ?? c.Valor, metodo, obs);
            }
            else if (c.Alvo == AlvosCobranca.SaldoOs && c.OrdemServicoId.HasValue)
            {
                var os = await _db.OrdensServico.Include(o => o.Financeiro).Include(o => o.Parcelas)
                    .FirstOrDefaultAsync(o => o.Id == c.OrdemServicoId, ct);
                if (os != null) RegistroRecebimento.QuitarSaldoOs(os, forma, c.Parcelas, obs, c.CriadoPorId);
            }
            // AVULSA: a venda de balcão é finalizada pela tela do PDV vinculando esta cobrança

            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            _log.LogInformation("[Pagamentos] Cobrança {Id} aprovada e lançada ({Alvo}, R$ {Valor})", c.Id, c.Alvo, c.ValorPago ?? c.Valor);
        }

        /// <summary>Pix pela chave da loja: o atendente confere no extrato do banco e confirma.</summary>
        public async Task ConfirmarManualAsync(CobrancaPagamento c, CancellationToken ct)
        {
            if (c.Status != StatusCobranca.Pendente) throw new ErroCobranca("Esta cobrança não está mais pendente.");
            if (c.Provedor != ProvedoresPagamento.PixChave) throw new ErroCobranca("Cobranças do Mercado Pago são confirmadas automaticamente.");
            c.Status = StatusCobranca.Aprovada;
            c.TipoPagamento = "pix";
            c.ValorPago = c.Valor;
            c.AprovadaEm = DateTime.UtcNow;
            await _db.SaveChangesAsync(ct);
            await AplicarBaixaAsync(c, ct);
        }

        public async Task CancelarAsync(CobrancaPagamento c, CancellationToken ct)
        {
            if (c.Status != StatusCobranca.Pendente) throw new ErroCobranca("Só é possível cancelar cobranças pendentes.");
            if (c.Provedor == ProvedoresPagamento.MercadoPago)
            {
                var cfg = await _db.ConfiguracoesLoja.FirstAsync(x => x.OticaId == c.OticaId, ct);
                var token = await TokenDaOticaAsync(cfg, ct);
                try
                {
                    if (EhOrder(c.GatewayId))
                        await _mp.CancelarOrderAsync(token, c.GatewayId!, Guid.NewGuid().ToString(), c.Meio == MeiosCobranca.Maquininha, ct);
                    else if (c.Meio == MeiosCobranca.Pix) await _mp.CancelarPagamentoAsync(token, c.GatewayId!, ct);
                }
                catch (ErroMercadoPago ex)
                {
                    // Pode ter sido paga nesse meio tempo: confere antes de desistir
                    await AtualizarAsync(c, ct);
                    if (c.Status == StatusCobranca.Aprovada) throw new ErroCobranca("A cobrança já foi paga e não pode ser cancelada.");
                    c.UltimoErro = ex.Message;
                }
            }
            c.Status = StatusCobranca.Cancelada;
            await _db.SaveChangesAsync(ct);
        }

        /// <summary>Estorno total (gestão). Devolve o dinheiro pelo Mercado Pago e desfaz o lançamento.</summary>
        public async Task EstornarAsync(CobrancaPagamento c, CancellationToken ct)
        {
            if (c.Status != StatusCobranca.Aprovada) throw new ErroCobranca("Só é possível estornar cobranças aprovadas.");
            if (c.Provedor == ProvedoresPagamento.MercadoPago)
            {
                var cfg = await _db.ConfiguracoesLoja.FirstAsync(x => x.OticaId == c.OticaId, ct);
                var token = await TokenDaOticaAsync(cfg, ct);
                if (EhOrder(c.GatewayId)) await _mp.EstornarOrderAsync(token, c.GatewayId!, Guid.NewGuid().ToString(), ct);
                else await _mp.EstornarPagamentoAsync(token, c.GatewayPagamentoId ?? c.GatewayId!, Guid.NewGuid().ToString(), ct);
            }

            var obs = $"Estornado em {DateTime.UtcNow:dd/MM/yyyy}";
            if (c.BaixaAplicada)
            {
                if (c.Alvo == AlvosCobranca.Parcela && c.ParcelaId.HasValue)
                {
                    var parcela = await _db.ParcelasPagamento.Include(p => p.OrdemServico).ThenInclude(o => o.Financeiro)
                        .FirstOrDefaultAsync(p => p.Id == c.ParcelaId, ct);
                    if (parcela != null) RegistroRecebimento.EstornarParcela(parcela, parcela.OrdemServico, obs);
                }
                else if (c.Alvo == AlvosCobranca.SaldoOs && c.OrdemServicoId.HasValue)
                {
                    var os = await _db.OrdensServico.Include(o => o.Financeiro).Include(o => o.Parcelas)
                        .FirstOrDefaultAsync(o => o.Id == c.OrdemServicoId, ct);
                    if (os != null) RegistroRecebimento.EstornarSaldoOs(os, c.ValorPago ?? c.Valor, obs);
                }
                else if (c.VendaBalcaoId.HasValue)
                {
                    var venda = await _db.VendasBalcao.FirstOrDefaultAsync(v => v.Id == c.VendaBalcaoId, ct);
                    if (venda != null) venda.Observacoes = ((venda.Observacoes ?? "") + $" | Pagamento estornado em {DateTime.UtcNow:dd/MM/yyyy}").Trim(' ', '|');
                }
            }
            c.Status = StatusCobranca.Estornada;
            await _db.SaveChangesAsync(ct);
        }

        // ================================================================== utilitários

        public string? UrlNotificacao(Guid oticaId, string urlBase)
        {
            var baseUrl = _mp.Opcoes.UrlPublica ?? urlBase;
            // O Mercado Pago só notifica endereços públicos HTTPS; em ambiente local vale a consulta automática
            if (!baseUrl.StartsWith("https://") || baseUrl.Contains("localhost") || baseUrl.Contains("127.0.0.1")) return null;
            return $"{baseUrl.TrimEnd('/')}/api/webhooks/mercadopago?otica={oticaId:N}";
        }

        private string? UrlRetorno(string urlBase)
        {
            var baseUrl = _mp.Opcoes.UrlPublica ?? urlBase;
            return baseUrl.StartsWith("https://") ? $"{baseUrl.TrimEnd('/')}/pagamento/concluido" : null;
        }

        /// <summary>Ids de order (API de Orders: Pix online e maquininha) começam com "ORD".</summary>
        public static bool EhOrder(string? gatewayId) => gatewayId != null && gatewayId.StartsWith("ORD", StringComparison.OrdinalIgnoreCase);

        public static string DescricaoMeio(string meio) => meio switch
        {
            MeiosCobranca.Pix => "Pix",
            MeiosCobranca.Link => "link de pagamento",
            MeiosCobranca.Maquininha => "maquininha",
            _ => meio
        };

        public static string QrPng(string conteudo)
        {
            using var gerador = new QRCodeGenerator();
            using var dados = gerador.CreateQrCode(conteudo, QRCodeGenerator.ECCLevel.M);
            return Convert.ToBase64String(new PngByteQRCode(dados).GetGraphic(8));
        }

        private static bool EmailValido(string? email) =>
            !string.IsNullOrWhiteSpace(email) && email.Contains('@') && email.Contains('.') && !email.Contains(' ');
    }
}
