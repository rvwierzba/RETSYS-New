using Microsoft.EntityFrameworkCore;
using RETSYS.Domain.Entities;
using RETSYS.Infrastructure.Data;
using RETSYS.Infrastructure.Tenancy;

namespace RETSYS.Web.Services.WhatsApp
{
    /// <summary>
    /// Serviço em segundo plano do WhatsApp (roda a cada minuto, dentro do container da aplicação):
    ///  1. ROTINA DIÁRIA por ótica (na hora configurada, fuso America/Sao_Paulo): enfileira aniversariantes,
    ///     recall anual, pós-venda e parcelas a vencer — conforme os gatilhos ligados pelo gestor.
    ///  2. ENVIO da fila (mensagens_whatsapp): renderiza o texto com dados atuais e envia pelo provedor,
    ///     com até 5 tentativas (backoff exponencial), respeitando a janela de 08:00 às 20:59.
    /// Roda em "modo sistema" (sem usuário), por isso TODA consulta aqui filtra OticaId explicitamente.
    /// </summary>
    public class WhatsAppWorker : BackgroundService
    {
        public const int MaxTentativas = 5;
        private const int LoteEnvio = 40;
        private static readonly TimeSpan Intervalo = TimeSpan.FromMinutes(1);

        private readonly IServiceScopeFactory _escopos;
        private readonly ILogger<WhatsAppWorker> _log;

        public WhatsAppWorker(IServiceScopeFactory escopos, ILogger<WhatsAppWorker> log)
        {
            _escopos = escopos;
            _log = log;
        }

        public static TimeZoneInfo FusoBrasil { get; } = ObterFuso();

        private static TimeZoneInfo ObterFuso()
        {
            foreach (var id in new[] { "America/Sao_Paulo", "E. South America Standard Time" })
            {
                try { return TimeZoneInfo.FindSystemTimeZoneById(id); } catch { /* tenta o próximo */ }
            }
            return TimeZoneInfo.CreateCustomTimeZone("BRT", TimeSpan.FromHours(-3), "BRT", "BRT");
        }

        public static DateTime AgoraLocal() => TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, FusoBrasil);

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            try { await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken); } catch (TaskCanceledException) { return; }

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await ExecutarCicloAsync(stoppingToken);
                }
                catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
                {
                    _log.LogError(ex, "[WhatsApp] Falha no ciclo do worker");
                }

                try { await Task.Delay(Intervalo, stoppingToken); } catch (TaskCanceledException) { return; }
            }
        }

        public async Task ExecutarCicloAsync(CancellationToken ct)
        {
            using var escopo = _escopos.CreateScope();
            escopo.ServiceProvider.GetRequiredService<ContextoTenant>().AtivarModoSistema();
            var db = escopo.ServiceProvider.GetRequiredService<ApplicationDbContext>();

            var configs = await db.ConfiguracoesLoja
                .Where(c => c.WhatsappProvedor != ProvedoresWhatsapp.Manual)
                .ToListAsync(ct);
            if (configs.Count == 0) return;

            var agora = AgoraLocal();
            foreach (var cfg in configs)
            {
                if (agora.Hour >= cfg.WhatsappHoraRotinaDiaria
                    && (cfg.WhatsappUltimaRotinaDiaria == null || cfg.WhatsappUltimaRotinaDiaria.Value.Date < agora.Date))
                {
                    try
                    {
                        var qtd = await EnfileirarRotinaDiariaAsync(db, cfg, agora.Date, ct);
                        cfg.WhatsappUltimaRotinaDiaria = DateTime.SpecifyKind(agora.Date, DateTimeKind.Utc);
                        await db.SaveChangesAsync(ct);
                        if (qtd > 0) _log.LogInformation("[WhatsApp] Rotina diária da ótica {Otica}: {Qtd} mensagens enfileiradas", cfg.OticaId, qtd);
                    }
                    catch (Exception ex)
                    {
                        _log.LogError(ex, "[WhatsApp] Falha na rotina diária da ótica {Otica}", cfg.OticaId);
                        db.ChangeTracker.Clear();
                    }
                }
            }

            await ProcessarFilaAsync(escopo.ServiceProvider, db, configs.ToDictionary(c => c.OticaId), agora, ct);
        }

        // ------------------------------------------------------------------ rotina diária

        public static async Task<int> EnfileirarRotinaDiariaAsync(ApplicationDbContext db, ConfiguracaoLoja cfg, DateTime hojeLocal, CancellationToken ct)
        {
            var novas = new List<MensagemWhatsapp>();
            var oticaId = cfg.OticaId;
            var hoje = DateTime.SpecifyKind(hojeLocal.Date, DateTimeKind.Utc);

            if (cfg.WhatsappAutoAniversario)
            {
                var aniversariantes = await db.Clientes
                    .Where(c => c.OticaId == oticaId && c.DataNascimento != null
                        && c.DataNascimento.Value.Month == hoje.Month && c.DataNascimento.Value.Day == hoje.Day
                        && c.Telefone != null && c.Telefone != "")
                    .Select(c => c.Id).ToListAsync(ct);
                novas.AddRange(aniversariantes.Select(id => Nova(oticaId, TiposMensagemWhatsapp.Aniversario, $"ANIVERSARIO:{id}:{hoje:yyyy}", clienteId: id)));
            }

            if (cfg.WhatsappAutoRecall)
            {
                // Exame/receita entre 365 e 395 dias atrás (janela de 30 dias tolera dias sem rotina)
                var inicio = hoje.AddDays(-395);
                var fim = hoje.AddDays(-365);
                var candidatos = await db.Clientes
                    .Where(c => c.OticaId == oticaId && c.Telefone != null && c.Telefone != "")
                    .Select(c => new
                    {
                        c.Id,
                        Referencia = c.Receitas.Where(r => r.Ativo).Max(r => (DateTime?)r.DataExame) ?? c.DataReceita
                    })
                    .Where(x => x.Referencia != null && x.Referencia >= inicio && x.Referencia <= fim)
                    .ToListAsync(ct);
                novas.AddRange(candidatos.Select(x => Nova(oticaId, TiposMensagemWhatsapp.Recall, $"RECALL:{x.Id}:{x.Referencia:yyyyMMdd}", clienteId: x.Id)));
            }

            if (cfg.WhatsappAutoPosVenda)
            {
                var inicio = hoje.AddDays(-14);
                var fim = hoje.AddDays(-7);
                var entregues = await db.OrdensServico
                    .Where(o => o.OticaId == oticaId && o.Ativo && o.Status == "ENTREGUE"
                        && o.DataEntregaReal != null && o.DataEntregaReal >= inicio && o.DataEntregaReal <= fim.AddDays(1))
                    .Select(o => new { o.Id, o.ClienteId }).ToListAsync(ct);
                novas.AddRange(entregues.Select(o => Nova(oticaId, TiposMensagemWhatsapp.PosVenda, $"POS_VENDA:{o.Id}", clienteId: o.ClienteId, osId: o.Id)));
            }

            if (cfg.WhatsappAutoParcelaVencendo)
            {
                var limite = hoje.AddDays(Math.Clamp(cfg.WhatsappDiasAntesVencimento, 0, 15) + 1);
                var parcelas = await db.ParcelasPagamento
                    .Where(p => p.OrdemServico.OticaId == oticaId && p.OrdemServico.Ativo && p.OrdemServico.Status != "CANCELADO"
                        && p.DataPagamento == null && p.DataVencimento >= hoje && p.DataVencimento < limite)
                    .Select(p => new { p.Id, p.OrdemServicoId, p.OrdemServico.ClienteId, p.DataVencimento }).ToListAsync(ct);
                novas.AddRange(parcelas.Select(p => Nova(oticaId, TiposMensagemWhatsapp.ParcelaVencendo,
                    $"PARCELA:{p.Id}:{p.DataVencimento:yyyyMMdd}", clienteId: p.ClienteId, osId: p.OrdemServicoId, parcelaId: p.Id)));
            }

            if (novas.Count == 0) return 0;

            var chaves = novas.Select(n => n.ChaveDeduplicacao).ToList();
            var existentes = (await db.MensagensWhatsapp
                .Where(m => m.OticaId == oticaId && chaves.Contains(m.ChaveDeduplicacao))
                .Select(m => m.ChaveDeduplicacao).ToListAsync(ct)).ToHashSet();

            var inserir = novas.Where(n => !existentes.Contains(n.ChaveDeduplicacao))
                .GroupBy(n => n.ChaveDeduplicacao).Select(g => g.First()).ToList();
            db.MensagensWhatsapp.AddRange(inserir);
            return inserir.Count;
        }

        private static MensagemWhatsapp Nova(Guid oticaId, string tipo, string chave, Guid? clienteId = null, Guid? osId = null, Guid? parcelaId = null) => new()
        {
            OticaId = oticaId,
            Tipo = tipo,
            ChaveDeduplicacao = chave,
            ClienteId = clienteId == Guid.Empty ? null : clienteId,
            OrdemServicoId = osId,
            ParcelaId = parcelaId,
            Status = StatusMensagemWhatsapp.Pendente,
            CriadoEm = DateTime.UtcNow,
            ProximaTentativaEm = DateTime.UtcNow
        };

        public static bool GatilhoLigado(ConfiguracaoLoja cfg, string tipo) => tipo switch
        {
            TiposMensagemWhatsapp.OsCriada => cfg.WhatsappAutoOsCriada,
            TiposMensagemWhatsapp.OsPronta => cfg.WhatsappAutoOsPronta,
            TiposMensagemWhatsapp.Aniversario => cfg.WhatsappAutoAniversario,
            TiposMensagemWhatsapp.Recall => cfg.WhatsappAutoRecall,
            TiposMensagemWhatsapp.PosVenda => cfg.WhatsappAutoPosVenda,
            TiposMensagemWhatsapp.ParcelaVencendo => cfg.WhatsappAutoParcelaVencendo,
            TiposMensagemWhatsapp.Teste => true,
            _ => false
        };

        // ------------------------------------------------------------------ envio

        private async Task ProcessarFilaAsync(IServiceProvider sp, ApplicationDbContext db, Dictionary<Guid, ConfiguracaoLoja> configs, DateTime agoraLocal, CancellationToken ct)
        {
            var agoraUtc = DateTime.UtcNow;
            var pendentes = await db.MensagensWhatsapp
                .Where(m => m.Status == StatusMensagemWhatsapp.Pendente && m.ProximaTentativaEm <= agoraUtc)
                .OrderBy(m => m.CriadoEm)
                .Take(LoteEnvio)
                .ToListAsync(ct);
            if (pendentes.Count == 0) return;

            var renderizador = sp.GetRequiredService<ServicoMensagensWhatsApp>();
            var envio = sp.GetRequiredService<ServicoEnvioWhatsApp>();
            bool dentroDaJanela = agoraLocal.Hour is >= 8 and < 21;

            foreach (var msg in pendentes)
            {
                if (ct.IsCancellationRequested) break;

                if (!configs.TryGetValue(msg.OticaId, out var cfg) || !GatilhoLigado(cfg, msg.Tipo))
                {
                    Finalizar(msg, StatusMensagemWhatsapp.Cancelada, "Automação desativada para este tipo de mensagem.");
                    continue;
                }

                if (!dentroDaJanela && msg.Tipo != TiposMensagemWhatsapp.Teste)
                {
                    msg.ProximaTentativaEm = ProximaAbertura(agoraLocal);
                    continue;
                }

                // Mesmo evento já enviado por outra mensagem (ex.: rotina e evento concorrentes)
                bool jaEnviada = await db.MensagensWhatsapp.AnyAsync(m => m.OticaId == msg.OticaId && m.Id != msg.Id
                    && m.ChaveDeduplicacao == msg.ChaveDeduplicacao && m.Status == StatusMensagemWhatsapp.Enviada, ct);
                if (jaEnviada)
                {
                    Finalizar(msg, StatusMensagemWhatsapp.Cancelada, "Duplicada: já enviada anteriormente.");
                    continue;
                }

                var conteudo = await renderizador.RenderizarAsync(msg, cfg, ct);
                if (conteudo == null)
                {
                    Finalizar(msg, StatusMensagemWhatsapp.Cancelada, "Registro de origem não encontrado.");
                    continue;
                }

                msg.Telefone = conteudo.Value.Telefone;
                msg.Texto = conteudo.Value.Texto;
                msg.Tentativas++;

                var resultado = await envio.EnviarAsync(cfg, msg.Telefone, msg.Texto, msg.Tipo, msg.Id, ct);
                if (resultado.Sucesso)
                {
                    msg.Status = StatusMensagemWhatsapp.Enviada;
                    msg.EnviadoEm = DateTime.UtcNow;
                    msg.UltimoErro = null;
                    await MarcarOsNotificadaAsync(db, msg, ct);
                }
                else if (resultado.Definitivo || msg.Tentativas >= MaxTentativas)
                {
                    Finalizar(msg, StatusMensagemWhatsapp.Falha, resultado.Erro);
                }
                else
                {
                    msg.UltimoErro = Truncar(resultado.Erro);
                    msg.ProximaTentativaEm = DateTime.UtcNow.AddMinutes(Math.Pow(2, msg.Tentativas) * 2);
                }

                await db.SaveChangesAsync(ct);
                await Task.Delay(TimeSpan.FromMilliseconds(1200), ct); // ritmo humano: evita bloqueio do número
            }

            await db.SaveChangesAsync(ct);
        }

        private static async Task MarcarOsNotificadaAsync(ApplicationDbContext db, MensagemWhatsapp msg, CancellationToken ct)
        {
            if (msg.OrdemServicoId == null) return;
            if (msg.Tipo != TiposMensagemWhatsapp.OsCriada && msg.Tipo != TiposMensagemWhatsapp.OsPronta) return;
            var os = await db.OrdensServico.FirstOrDefaultAsync(o => o.Id == msg.OrdemServicoId && o.OticaId == msg.OticaId, ct);
            if (os == null) return;
            if (msg.Tipo == TiposMensagemWhatsapp.OsCriada) os.WhatsAppNotificadoCriacao = true;
            else os.WhatsAppNotificadoPronto = true;
        }

        private static void Finalizar(MensagemWhatsapp msg, string status, string? erro)
        {
            msg.Status = status;
            msg.UltimoErro = Truncar(erro);
        }

        private static string? Truncar(string? texto) => texto == null ? null : (texto.Length > 1000 ? texto[..1000] : texto);

        private static DateTime ProximaAbertura(DateTime agoraLocal)
        {
            var abertura = agoraLocal.Hour >= 21 ? agoraLocal.Date.AddDays(1).AddHours(8) : agoraLocal.Date.AddHours(8);
            return TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(abertura, DateTimeKind.Unspecified), FusoBrasil);
        }
    }
}
