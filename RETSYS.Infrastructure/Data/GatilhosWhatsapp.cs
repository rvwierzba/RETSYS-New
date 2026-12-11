using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using RETSYS.Domain.Entities;

namespace RETSYS.Infrastructure.Data
{
    /// <summary>
    /// Enfileira mensagens automáticas de WhatsApp a partir das mudanças rastreadas no SaveChanges.
    /// Por ficar no SaveChanges, cobre TODOS os caminhos que criam uma OS ou a marcam como PRONTA
    /// (emissão, kanban, laboratório, edição administrativa...), e a mensagem é gravada na mesma transação.
    /// O texto é montado depois, pelo worker, no momento do envio.
    /// </summary>
    internal static class GatilhosWhatsapp
    {
        public static void EnfileirarEventos(ApplicationDbContext db)
        {
            var eventos = new List<(OrdemServico Os, string Tipo)>();

            foreach (var entrada in db.ChangeTracker.Entries<OrdemServico>())
            {
                var os = entrada.Entity;
                if (!os.Ativo || os.IsRetroativa) continue;

                if (entrada.State == EntityState.Added && !os.WhatsAppNotificadoCriacao)
                {
                    eventos.Add((os, TiposMensagemWhatsapp.OsCriada));
                }
                else if (entrada.State == EntityState.Modified)
                {
                    var status = entrada.Property(o => o.Status);
                    var anterior = status.OriginalValue as string;
                    if (status.IsModified && EhPronta(os.Status) && !EhPronta(anterior) && !os.WhatsAppNotificadoPronto)
                    {
                        eventos.Add((os, TiposMensagemWhatsapp.OsPronta));
                    }
                }
            }

            if (eventos.Count == 0) return;

            var oticas = eventos.Select(e => e.Os.OticaId).Distinct().ToList();
            var configs = db.ConfiguracoesLoja
                .IgnoreQueryFilters()
                .AsNoTracking()
                .Where(c => oticas.Contains(c.OticaId))
                .ToList()
                .ToDictionary(c => c.OticaId);

            foreach (var (os, tipo) in eventos)
            {
                if (!configs.TryGetValue(os.OticaId, out var cfg) || !cfg.WhatsappAutomacaoAtiva) continue;
                bool ligado = tipo == TiposMensagemWhatsapp.OsCriada ? cfg.WhatsappAutoOsCriada : cfg.WhatsappAutoOsPronta;
                if (!ligado) continue;

                var chave = $"{tipo}:{os.Id}";
                bool jaExiste = db.MensagensWhatsapp.IgnoreQueryFilters().Any(m => m.OticaId == os.OticaId && m.ChaveDeduplicacao == chave)
                    || db.ChangeTracker.Entries<MensagemWhatsapp>().Any(m => m.Entity.ChaveDeduplicacao == chave);
                if (jaExiste) continue;

                db.MensagensWhatsapp.Add(new MensagemWhatsapp
                {
                    OticaId = os.OticaId,
                    Tipo = tipo,
                    ClienteId = os.ClienteId == Guid.Empty ? null : os.ClienteId,
                    OrdemServicoId = os.Id,
                    ChaveDeduplicacao = chave,
                    Status = StatusMensagemWhatsapp.Pendente,
                    CriadoEm = DateTime.UtcNow,
                    ProximaTentativaEm = DateTime.UtcNow
                });
            }
        }

        private static bool EhPronta(string? status) =>
            string.Equals(status, "PRONTA", StringComparison.OrdinalIgnoreCase)
            || string.Equals(status, "PRONTO", StringComparison.OrdinalIgnoreCase);
    }
}
