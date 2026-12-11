using Microsoft.EntityFrameworkCore;
using RETSYS.Domain.Entities;
using RETSYS.Infrastructure.Data;
using RETSYS.Infrastructure.Tenancy;

namespace RETSYS.Web.Services.Pagamentos
{
    /// <summary>
    /// Rede de segurança das cobranças (roda a cada minuto, em modo sistema):
    ///  1. consulta no Mercado Pago as cobranças pendentes das últimas 72h — cobre webhooks perdidos e
    ///     ambientes sem endereço público (o lançamento continua sendo único: ServicoCobrancas.AplicarBaixaAsync);
    ///  2. renova o token OAuth das óticas que vencem em menos de 30 dias.
    /// </summary>
    public sealed class CobrancasWorker : BackgroundService
    {
        private readonly IServiceScopeFactory _escopos;
        private readonly ILogger<CobrancasWorker> _log;
        private DateTime _ultimaRenovacao = DateTime.MinValue;

        public CobrancasWorker(IServiceScopeFactory escopos, ILogger<CobrancasWorker> log)
        {
            _escopos = escopos;
            _log = log;
        }

        protected override async Task ExecuteAsync(CancellationToken ct)
        {
            try { await Task.Delay(TimeSpan.FromSeconds(45), ct); } catch (TaskCanceledException) { return; }
            while (!ct.IsCancellationRequested)
            {
                try { await CicloAsync(ct); }
                catch (Exception ex) when (!ct.IsCancellationRequested) { _log.LogError(ex, "[Pagamentos] Falha no ciclo de cobranças"); }
                try { await Task.Delay(TimeSpan.FromMinutes(1), ct); } catch (TaskCanceledException) { return; }
            }
        }

        private async Task CicloAsync(CancellationToken ct)
        {
            using var escopo = _escopos.CreateScope();
            escopo.ServiceProvider.GetRequiredService<ContextoTenant>().AtivarModoSistema();
            var db = escopo.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var servico = escopo.ServiceProvider.GetRequiredService<ServicoCobrancas>();

            var desde = DateTime.UtcNow.AddHours(-72);
            var pendentes = await db.CobrancasPagamento
                .Where(c => c.Status == StatusCobranca.Pendente && c.Provedor == ProvedoresPagamento.MercadoPago && c.CriadoEm >= desde)
                .OrderBy(c => c.CriadoEm).Take(60).ToListAsync(ct);
            foreach (var c in pendentes)
            {
                try { await servico.AtualizarAsync(c, ct); }
                catch (Exception ex) { _log.LogWarning(ex, "[Pagamentos] Não foi possível atualizar a cobrança {Id}", c.Id); }
            }

            // Pendentes muito antigas (sem resposta do provedor) deixam de ser acompanhadas
            await db.CobrancasPagamento
                .Where(c => c.Status == StatusCobranca.Pendente && c.Provedor == ProvedoresPagamento.MercadoPago && c.CriadoEm < desde)
                .ExecuteUpdateAsync(s => s.SetProperty(c => c.Status, StatusCobranca.Expirada), ct);

            if (DateTime.UtcNow - _ultimaRenovacao > TimeSpan.FromHours(6))
            {
                _ultimaRenovacao = DateTime.UtcNow;
                var limite = DateTime.UtcNow.AddDays(30);
                var vencendo = await db.ConfiguracoesLoja
                    .Where(c => c.MercadoPagoConectado && c.MercadoPagoModoConexao == "OAUTH" && c.MercadoPagoTokenExpiraEm < limite)
                    .ToListAsync(ct);
                foreach (var cfg in vencendo)
                {
                    try { await servico.RenovarTokenAsync(cfg, ct); _log.LogInformation("[Pagamentos] Token Mercado Pago renovado para a ótica {Otica}", cfg.OticaId); }
                    catch (Exception ex) { _log.LogWarning(ex, "[Pagamentos] Falha ao renovar token da ótica {Otica}", cfg.OticaId); }
                }
            }
        }
    }
}
