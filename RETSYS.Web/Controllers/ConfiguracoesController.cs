using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RETSYS.Web.Infrastructure;
using RETSYS.Web.Services.WhatsApp;
using Microsoft.EntityFrameworkCore;
using InertiaCore;
using RETSYS.Infrastructure.Data;
using RETSYS.Domain.Entities;

namespace RETSYS.Web.Controllers
{
    /// <summary>
    /// Parâmetros da ótica ativa (somente GESTÃO: Admin da loja, Dono da rede, Sistema):
    /// identificação, PIX, % padrão do meio par e WhatsApp (provedor, gatilhos automáticos, mensagens e fila).
    /// </summary>
    [Authorize(Policy = Politicas.Gestao)]
    public class ConfiguracoesController : TenantController
    {
        /// <summary>Valor exibido no lugar de tokens já gravados (o token real nunca vai ao navegador).</summary>
        public const string Mascara = "••••••••";

        // Mantidos por compatibilidade: a fonte oficial dos textos padrão é ServicoMensagensWhatsApp
        public const string TEMPLATE_CADASTRO_PADRAO = ServicoMensagensWhatsApp.TemplateCadastroPadrao;
        public const string TEMPLATE_PRONTO_PADRAO = ServicoMensagensWhatsApp.TemplateProntoPadrao;

        private readonly ApplicationDbContext _context;
        private readonly ServicoEnvioWhatsApp _envio;
        private readonly RETSYS.Web.Services.Pagamentos.ServicoCobrancas _cobrancas;
        private readonly RETSYS.Web.Services.Pagamentos.ClienteMercadoPago _mp;

        public ConfiguracoesController(ApplicationDbContext context, ServicoEnvioWhatsApp envio,
            RETSYS.Web.Services.Pagamentos.ServicoCobrancas cobrancas, RETSYS.Web.Services.Pagamentos.ClienteMercadoPago mp)
        {
            _context = context;
            _envio = envio;
            _cobrancas = cobrancas;
            _mp = mp;
        }

        // =====================================================================================
        // PAGAMENTOS: Mercado Pago (conta da própria ótica) e Pix pela chave da loja
        // =====================================================================================

        private IActionResult VoltarPagamentos(string tipo, string mensagem)
        {
            MensagemFlash.Definir(HttpContext, tipo, mensagem);
            return Redirect("/configuracoes#pagamentos");
        }

        /// <summary>Passo 1 do OAuth: leva o gestor ao Mercado Pago para autorizar o RETSYS na conta da ótica.</summary>
        [HttpGet("/configuracoes/mercadopago/conectar")]
        public IActionResult ConectarMercadoPago()
        {
            if (!_mp.Opcoes.OAuthConfigurado)
                return VoltarPagamentos("erro", "A conexão automática com o Mercado Pago ainda não foi habilitada no servidor. Use a opção de colar o access token.");
            var oticaId = ObterOticaId();
            var state = Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(16));
            var verifier = RETSYS.Web.Services.Pagamentos.ClienteMercadoPago.NovoCodeVerifier();
            HttpContext.Session.SetString("MP:state", state);
            HttpContext.Session.SetString("MP:verifier", verifier);
            HttpContext.Session.SetString("MP:otica", oticaId.ToString());
            return Redirect(_mp.UrlAutorizacao(state, verifier));
        }

        /// <summary>Passo 2 do OAuth: o Mercado Pago devolve o gestor com o código de autorização.</summary>
        [HttpGet("/configuracoes/mercadopago/retorno")]
        public async Task<IActionResult> RetornoMercadoPago([FromQuery] string? code, [FromQuery] string? state, [FromQuery] string? error, CancellationToken ct)
        {
            var stateEsperado = HttpContext.Session.GetString("MP:state");
            var verifier = HttpContext.Session.GetString("MP:verifier");
            var oticaSessao = HttpContext.Session.GetString("MP:otica");
            HttpContext.Session.Remove("MP:state");
            HttpContext.Session.Remove("MP:verifier");
            HttpContext.Session.Remove("MP:otica");

            if (!string.IsNullOrEmpty(error)) return VoltarPagamentos("erro", "A autorização foi cancelada no Mercado Pago.");
            if (string.IsNullOrEmpty(code) || stateEsperado == null || state != stateEsperado || verifier == null
                || oticaSessao != ObterOticaId().ToString())
                return VoltarPagamentos("erro", "Não foi possível validar o retorno do Mercado Pago. Tente conectar novamente.");

            try
            {
                var token = await _mp.TrocarCodigoAsync(code, verifier, ct);
                var conta = await _mp.ObterContaAsync(token.AccessToken, ct);
                var cfg = await ObterOuCriarConfigAsync();
                if (cfg == null) return VoltarPagamentos("erro", "Ótica não identificada.");
                _cobrancas.SalvarToken(cfg, token with { UserId = token.UserId ?? conta.Id }, "OAUTH");
                cfg.MercadoPagoContaNome = conta.Nome;
                cfg.MercadoPagoConectadoEm = DateTime.UtcNow;
                await _context.SaveChangesAsync(ct);
                return VoltarPagamentos("sucesso", $"Conta Mercado Pago conectada: {conta.Nome}.");
            }
            catch (RETSYS.Web.Services.Pagamentos.ErroMercadoPago ex)
            {
                return VoltarPagamentos("erro", $"O Mercado Pago recusou a conexão. {ex.Message}");
            }
        }

        /// <summary>Alternativa ao OAuth: o gestor cola o Access Token de produção da conta da ótica.</summary>
        [HttpPost("/configuracoes/mercadopago/token")]
        public async Task<IActionResult> SalvarTokenMercadoPago([FromBody] DtoTokenMercadoPago dados, CancellationToken ct)
        {
            var token = dados?.AccessToken?.Trim();
            if (string.IsNullOrEmpty(token) || token.Length < 20)
                return VoltarPagamentos("erro", "Cole o Access Token completo da conta Mercado Pago da ótica.");
            try
            {
                var conta = await _mp.ObterContaAsync(token, ct);
                var cfg = await ObterOuCriarConfigAsync();
                if (cfg == null) return VoltarPagamentos("erro", "Ótica não identificada.");
                _cobrancas.SalvarToken(cfg, new RETSYS.Web.Services.Pagamentos.TokenMercadoPago(token, null, 0, conta.Id,
                    !token.StartsWith("TEST-")), "MANUAL");
                cfg.MercadoPagoContaNome = conta.Nome;
                cfg.MercadoPagoConectadoEm = DateTime.UtcNow;
                await _context.SaveChangesAsync(ct);
                return VoltarPagamentos("sucesso", $"Conta Mercado Pago conectada: {conta.Nome}.");
            }
            catch (RETSYS.Web.Services.Pagamentos.ErroMercadoPago ex)
            {
                return VoltarPagamentos("erro", $"Token recusado pelo Mercado Pago. {ex.Message}");
            }
        }

        [HttpPost("/configuracoes/mercadopago/desconectar")]
        public async Task<IActionResult> DesconectarMercadoPago()
        {
            var cfg = await ObterOuCriarConfigAsync();
            if (cfg != null)
            {
                RETSYS.Web.Services.Pagamentos.ServicoCobrancas.Desconectar(cfg);
                await _context.SaveChangesAsync();
            }
            return VoltarPagamentos("sucesso", "Conta Mercado Pago desconectada. As cobranças voltam a ser registradas manualmente.");
        }

        /// <summary>Maquininhas Point da conta conectada (para o gestor escolher a do balcão).</summary>
        [HttpGet("/api/configuracoes/mercadopago/terminais")]
        public async Task<IActionResult> ListarTerminais(CancellationToken ct)
        {
            var cfg = await ObterOuCriarConfigAsync();
            if (cfg == null || !cfg.MercadoPagoConectado) return BadRequest(new { mensagem = "Conecte a conta Mercado Pago primeiro." });
            try
            {
                var token = await _cobrancas.TokenDaOticaAsync(cfg, ct);
                var lista = await _mp.ListarTerminaisAsync(token, ct);
                return Ok(lista.Select(t => new { id = t.Id, modo = t.Modo }));
            }
            catch (Exception ex) when (ex is RETSYS.Web.Services.Pagamentos.ErroMercadoPago or RETSYS.Web.Services.Pagamentos.ErroCobranca)
            {
                return StatusCode(502, new { mensagem = ex.Message });
            }
        }

        [HttpPost("/configuracoes/mercadopago/terminal")]
        public async Task<IActionResult> SalvarTerminal([FromBody] DtoTerminal dados, CancellationToken ct)
        {
            var cfg = await ObterOuCriarConfigAsync();
            if (cfg == null || !cfg.MercadoPagoConectado) return VoltarPagamentos("erro", "Conecte a conta Mercado Pago primeiro.");

            if (string.IsNullOrWhiteSpace(dados?.TerminalId))
            {
                cfg.MercadoPagoTerminalId = null;
                cfg.MercadoPagoTerminalNome = null;
                await _context.SaveChangesAsync(ct);
                return VoltarPagamentos("sucesso", "Maquininha desvinculada.");
            }
            try
            {
                var token = await _cobrancas.TokenDaOticaAsync(cfg, ct);
                // A maquininha precisa estar em modo PDV para receber as cobranças enviadas pelo sistema
                await _mp.AtivarModoPdvAsync(token, dados.TerminalId.Trim(), ct);
                cfg.MercadoPagoTerminalId = dados.TerminalId.Trim();
                cfg.MercadoPagoTerminalNome = string.IsNullOrWhiteSpace(dados.Nome) ? "Maquininha do balcão" : dados.Nome.Trim();
                await _context.SaveChangesAsync(ct);
                return VoltarPagamentos("sucesso", "Maquininha vinculada. Reinicie a Point para ativar o modo integrado, se ela pedir.");
            }
            catch (Exception ex) when (ex is RETSYS.Web.Services.Pagamentos.ErroMercadoPago or RETSYS.Web.Services.Pagamentos.ErroCobranca)
            {
                return VoltarPagamentos("erro", $"Não foi possível vincular a maquininha. {ex.Message}");
            }
        }

        [HttpPost("/configuracoes/pagamentos")]
        public async Task<IActionResult> SalvarPagamentos([FromBody] DtoPagamentos dados)
        {
            var cfg = await ObterOuCriarConfigAsync();
            if (cfg == null || dados == null) return VoltarPagamentos("erro", "Ótica não identificada.");

            var chave = dados.PixChave?.Trim();
            if (!string.IsNullOrEmpty(chave))
            {
                try
                {
                    // Valida gerando um código de teste
                    RETSYS.Infrastructure.Pagamentos.PixBrCode.Gerar(chave, dados.PixNomeRecebedor ?? cfg.NomeLoja, dados.PixCidade ?? "BRASIL", 1m);
                }
                catch (ArgumentException ex) { return VoltarPagamentos("erro", ex.Message); }
            }
            cfg.PixChave = string.IsNullOrEmpty(chave) ? null : chave;
            cfg.PixNomeRecebedor = dados.PixNomeRecebedor?.Trim();
            cfg.PixCidade = dados.PixCidade?.Trim();
            cfg.MercadoPagoParcelasMaximas = Math.Clamp(dados.ParcelasMaximas ?? 12, 1, 12);
            await _context.SaveChangesAsync();
            return VoltarPagamentos("sucesso", "Configurações de pagamento salvas.");
        }

        private async Task<ConfiguracaoLoja?> ObterOuCriarConfigAsync()
        {
            var oticaId = ObterOticaId();
            if (oticaId == Guid.Empty) return null;

            var config = await _context.ConfiguracoesLoja.FirstOrDefaultAsync(c => c.OticaId == oticaId);
            if (config != null) return config;

            var otica = await _context.Oticas.FirstOrDefaultAsync(o => o.Id == oticaId);
            config = new ConfiguracaoLoja
            {
                Id = Guid.NewGuid(),
                OticaId = oticaId,
                NomeLoja = otica?.Nome ?? "Ótica RETSYS",
                Cnpj = "",
                PixApiKey = "",
                WhatsappNumero = "",
                WhatsappMsgCadastroTemplate = ServicoMensagensWhatsApp.TemplateCadastroPadrao,
                WhatsappMsgProntoTemplate = ServicoMensagensWhatsApp.TemplateProntoPadrao
            };
            _context.ConfiguracoesLoja.Add(config);
            await _context.SaveChangesAsync();
            return config;
        }

        [HttpGet("/configuracoes")]
        public async Task<IActionResult> Index()
        {
            var config = await ObterOuCriarConfigAsync();
            if (config == null)
            {
                MensagemFlash.Definir(HttpContext, "erro", "Ótica não identificada. Faça login novamente.");
                return Redirect("/dashboard");
            }

            var desde = DateTime.UtcNow.AddDays(-30);
            var resumoFila = await _context.MensagensWhatsapp
                .Where(m => m.OticaId == config.OticaId && m.CriadoEm >= desde)
                .GroupBy(m => m.Status)
                .Select(g => new { status = g.Key, total = g.Count() })
                .ToListAsync();

            var ultimas = await _context.MensagensWhatsapp
                .Where(m => m.OticaId == config.OticaId)
                .OrderByDescending(m => m.CriadoEm)
                .Take(60)
                .Select(m => new
                {
                    id = m.Id,
                    tipo = m.Tipo,
                    status = m.Status,
                    cliente = m.Cliente != null ? m.Cliente.Nome : null,
                    numeroOs = m.OrdemServico != null ? m.OrdemServico.NumeroOS : null,
                    telefone = m.Telefone,
                    texto = m.Texto,
                    tentativas = m.Tentativas,
                    erro = m.UltimoErro,
                    criadoEm = m.CriadoEm,
                    enviadoEm = m.EnviadoEm,
                    proximaTentativaEm = m.ProximaTentativaEm
                })
                .ToListAsync();

            return Inertia.Render("Configuracoes/Index", new
            {
                NomeLoja = config.NomeLoja,
                Cnpj = config.Cnpj ?? "",
                PixApiKey = config.PixApiKey ?? "",
                WhatsappNumero = config.WhatsappNumero ?? "",
                WhatsappMsgCadastroTemplate = ServicoMensagensWhatsApp.TemplateDoTipo(config, TiposMensagemWhatsapp.OsCriada),
                WhatsappMsgProntoTemplate = ServicoMensagensWhatsApp.TemplateDoTipo(config, TiposMensagemWhatsapp.OsPronta),
                TemplatePadraoCadastro = ServicoMensagensWhatsApp.TemplateCadastroPadrao,
                TemplatePadraoPronto = ServicoMensagensWhatsApp.TemplateProntoPadrao,
                whatsapp = new
                {
                    provedor = config.WhatsappProvedor,
                    provedores = ProvedoresWhatsapp.Todos,
                    apiUrl = config.WhatsappApiUrl ?? "",
                    apiToken = string.IsNullOrWhiteSpace(config.WhatsappApiToken) ? "" : Mascara,
                    instancia = config.WhatsappInstancia ?? "",
                    clientToken = string.IsNullOrWhiteSpace(config.WhatsappClientToken) ? "" : Mascara,
                    autoOsCriada = config.WhatsappAutoOsCriada,
                    autoOsPronta = config.WhatsappAutoOsPronta,
                    autoAniversario = config.WhatsappAutoAniversario,
                    autoRecall = config.WhatsappAutoRecall,
                    autoPosVenda = config.WhatsappAutoPosVenda,
                    autoParcelaVencendo = config.WhatsappAutoParcelaVencendo,
                    horaRotinaDiaria = config.WhatsappHoraRotinaDiaria,
                    diasAntesVencimento = config.WhatsappDiasAntesVencimento,
                    msgAniversario = ServicoMensagensWhatsApp.TemplateDoTipo(config, TiposMensagemWhatsapp.Aniversario),
                    msgRecall = ServicoMensagensWhatsApp.TemplateDoTipo(config, TiposMensagemWhatsapp.Recall),
                    msgPosVenda = ServicoMensagensWhatsApp.TemplateDoTipo(config, TiposMensagemWhatsapp.PosVenda),
                    msgParcela = ServicoMensagensWhatsApp.TemplateDoTipo(config, TiposMensagemWhatsapp.ParcelaVencendo),
                    padroes = new
                    {
                        aniversario = ServicoMensagensWhatsApp.TemplateAniversarioPadrao,
                        recall = ServicoMensagensWhatsApp.TemplateRecallPadrao,
                        posVenda = ServicoMensagensWhatsApp.TemplatePosVendaPadrao,
                        parcela = ServicoMensagensWhatsApp.TemplateParcelaPadrao
                    },
                    pendencias = ServicoEnvioWhatsApp.ValidarConfiguracao(config),
                    resumoFila,
                    fila = ultimas
                },
                percentualMeioPar = config.PercentualMeioPar,
                pagamentos = new
                {
                    oauthDisponivel = _mp.Opcoes.OAuthConfigurado,
                    conectado = config.MercadoPagoConectado,
                    modoConexao = config.MercadoPagoModoConexao,
                    contaNome = config.MercadoPagoContaNome,
                    conectadoEm = config.MercadoPagoConectadoEm,
                    tokenExpiraEm = config.MercadoPagoTokenExpiraEm,
                    modoTeste = config.MercadoPagoModoTeste,
                    terminalId = config.MercadoPagoTerminalId,
                    terminalNome = config.MercadoPagoTerminalNome,
                    parcelasMaximas = config.MercadoPagoParcelasMaximas,
                    pixChave = config.PixChave ?? "",
                    pixNomeRecebedor = config.PixNomeRecebedor ?? config.NomeLoja,
                    pixCidade = config.PixCidade ?? "",
                    webhookUrl = (_mp.Opcoes.UrlPublica ?? $"https://{Request.Host}") + "/api/webhooks/mercadopago",
                    redirectUri = _mp.Opcoes.RedirectUri
                }
            });
        }

        [HttpPost("/configuracoes")]
        public async Task<IActionResult> Salvar([FromBody] DtoConfigSalvar dados)
        {
            var config = await ObterOuCriarConfigAsync();
            if (config == null || dados == null)
            {
                MensagemFlash.Definir(HttpContext, "erro", "Ótica não identificada. Faça login novamente.");
                return RedirectToAction(nameof(Index));
            }

            if (!string.IsNullOrWhiteSpace(dados.NomeLoja)) config.NomeLoja = dados.NomeLoja.Trim();
            config.Cnpj = dados.Cnpj?.Trim() ?? "";
            config.PixApiKey = dados.PixApiKey?.Trim() ?? "";
            config.WhatsappNumero = dados.WhatsappNumero?.Trim() ?? "";
            config.WhatsappMsgCadastroTemplate = dados.WhatsappMsgCadastroTemplate?.Trim();
            config.WhatsappMsgProntoTemplate = dados.WhatsappMsgProntoTemplate?.Trim();

            if (dados.PercentualMeioPar.HasValue)
            {
                config.PercentualMeioPar = Math.Clamp(dados.PercentualMeioPar.Value, 1m, 100m);
            }

            var w = dados.Whatsapp;
            if (w != null)
            {
                var provedor = (w.Provedor ?? ProvedoresWhatsapp.Manual).Trim().ToUpperInvariant();
                config.WhatsappProvedor = ProvedoresWhatsapp.Todos.Contains(provedor) ? provedor : ProvedoresWhatsapp.Manual;
                config.WhatsappApiUrl = w.ApiUrl?.Trim();
                config.WhatsappInstancia = w.Instancia?.Trim();
                // Máscara = manter o token já gravado; vazio = remover
                if (w.ApiToken != Mascara) config.WhatsappApiToken = string.IsNullOrWhiteSpace(w.ApiToken) ? null : w.ApiToken.Trim();
                if (w.ClientToken != Mascara) config.WhatsappClientToken = string.IsNullOrWhiteSpace(w.ClientToken) ? null : w.ClientToken.Trim();

                config.WhatsappAutoOsCriada = w.AutoOsCriada;
                config.WhatsappAutoOsPronta = w.AutoOsPronta;
                config.WhatsappAutoAniversario = w.AutoAniversario;
                config.WhatsappAutoRecall = w.AutoRecall;
                config.WhatsappAutoPosVenda = w.AutoPosVenda;
                config.WhatsappAutoParcelaVencendo = w.AutoParcelaVencendo;
                config.WhatsappHoraRotinaDiaria = Math.Clamp(w.HoraRotinaDiaria ?? 9, 8, 20);
                config.WhatsappDiasAntesVencimento = Math.Clamp(w.DiasAntesVencimento ?? 2, 0, 15);
                config.WhatsappMsgAniversarioTemplate = w.MsgAniversario?.Trim();
                config.WhatsappMsgRecallTemplate = w.MsgRecall?.Trim();
                config.WhatsappMsgPosVendaTemplate = w.MsgPosVenda?.Trim();
                config.WhatsappMsgParcelaTemplate = w.MsgParcela?.Trim();
            }

            await _context.SaveChangesAsync();

            var pendencias = ServicoEnvioWhatsApp.ValidarConfiguracao(config);
            if (config.WhatsappAutomacaoAtiva && pendencias.Count > 0)
            {
                MensagemFlash.Definir(HttpContext, "erro", "Configurações salvas, mas o envio automático não vai funcionar ainda: " + string.Join(" ", pendencias));
            }
            else
            {
                MensagemFlash.Definir(HttpContext, "sucesso", "Configurações da loja salvas com sucesso.");
            }

            return RedirectToAction(nameof(Index));
        }

        /// <summary>Envia AGORA uma mensagem de teste para o número informado e registra o resultado na fila.</summary>
        [HttpPost("/configuracoes/whatsapp/testar")]
        public async Task<IActionResult> TestarWhatsApp([FromBody] DtoTesteWhatsApp dados)
        {
            var config = await ObterOuCriarConfigAsync();
            if (config == null) return RedirectToAction(nameof(Index));

            var telefone = TelefoneWhatsApp.Normalizar(dados?.Telefone);
            if (string.IsNullOrEmpty(telefone))
            {
                MensagemFlash.Definir(HttpContext, "erro", "Informe um telefone válido com DDD para o teste.");
                return RedirectToAction(nameof(Index));
            }

            var texto = $"✅ Teste de integração do RETSYS ({config.NomeLoja}) em {WhatsAppWorker.AgoraLocal():dd/MM/yyyy HH:mm}. Se você recebeu esta mensagem, o envio automático está funcionando.";
            var msg = new MensagemWhatsapp
            {
                OticaId = config.OticaId,
                Tipo = TiposMensagemWhatsapp.Teste,
                Telefone = telefone,
                Texto = texto,
                ChaveDeduplicacao = $"TESTE:{Guid.NewGuid():N}",
                Tentativas = 1
            };

            var resultado = await _envio.EnviarAsync(config, telefone, texto, msg.Tipo, msg.Id, HttpContext.RequestAborted);
            msg.Status = resultado.Sucesso ? StatusMensagemWhatsapp.Enviada : StatusMensagemWhatsapp.Falha;
            msg.EnviadoEm = resultado.Sucesso ? DateTime.UtcNow : null;
            msg.UltimoErro = resultado.Erro;
            _context.MensagensWhatsapp.Add(msg);
            await _context.SaveChangesAsync();

            MensagemFlash.Definir(HttpContext, resultado.Sucesso ? "sucesso" : "erro",
                resultado.Sucesso ? "Mensagem de teste enviada! Confira o WhatsApp do número informado." : $"Falha no teste: {resultado.Erro}");
            return RedirectToAction(nameof(Index));
        }

        [HttpPost("/configuracoes/whatsapp/reenviar/{id:guid}")]
        public async Task<IActionResult> Reenviar(Guid id)
        {
            var oticaId = ObterOticaId();
            var msg = await _context.MensagensWhatsapp.FirstOrDefaultAsync(m => m.Id == id && m.OticaId == oticaId);
            if (msg != null && msg.Tipo != TiposMensagemWhatsapp.Teste && msg.Status != StatusMensagemWhatsapp.Enviada)
            {
                msg.Status = StatusMensagemWhatsapp.Pendente;
                msg.Tentativas = 0;
                msg.UltimoErro = null;
                msg.ProximaTentativaEm = DateTime.UtcNow;
                await _context.SaveChangesAsync();
                MensagemFlash.Definir(HttpContext, "sucesso", "Mensagem recolocada na fila de envio.");
            }
            return RedirectToAction(nameof(Index));
        }

        [HttpPost("/configuracoes/whatsapp/cancelar/{id:guid}")]
        public async Task<IActionResult> Cancelar(Guid id)
        {
            var oticaId = ObterOticaId();
            var msg = await _context.MensagensWhatsapp.FirstOrDefaultAsync(m => m.Id == id && m.OticaId == oticaId);
            if (msg != null && msg.Status == StatusMensagemWhatsapp.Pendente)
            {
                msg.Status = StatusMensagemWhatsapp.Cancelada;
                msg.UltimoErro = "Cancelada manualmente.";
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }
    }

    public record DtoConfigSalvar(
        string NomeLoja,
        string Cnpj,
        string? PixApiKey,
        string? WhatsappNumero,
        string? WhatsappMsgCadastroTemplate,
        string? WhatsappMsgProntoTemplate,
        decimal? PercentualMeioPar = null,
        DtoConfigWhatsApp? Whatsapp = null);

    public record DtoConfigWhatsApp(
        string? Provedor,
        string? ApiUrl,
        string? ApiToken,
        string? Instancia,
        string? ClientToken,
        bool AutoOsCriada,
        bool AutoOsPronta,
        bool AutoAniversario,
        bool AutoRecall,
        bool AutoPosVenda,
        bool AutoParcelaVencendo,
        int? HoraRotinaDiaria,
        int? DiasAntesVencimento,
        string? MsgAniversario,
        string? MsgRecall,
        string? MsgPosVenda,
        string? MsgParcela);

    public record DtoTesteWhatsApp(string? Telefone);
    public record DtoTokenMercadoPago(string? AccessToken);
    public record DtoTerminal(string? TerminalId, string? Nome);
    public record DtoPagamentos(string? PixChave, string? PixNomeRecebedor, string? PixCidade, int? ParcelasMaximas);
}
