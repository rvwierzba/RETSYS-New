using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RETSYS.Domain.Entities;
using RETSYS.Infrastructure.Data;
using RETSYS.Infrastructure.Tenancy;
using RETSYS.Web.Services.Pagamentos;

namespace RETSYS.Web.Controllers
{
    /// <summary>
    /// Notificações do Mercado Pago (pagamentos e orders da maquininha).
    /// Segurança: o conteúdo da notificação NUNCA é usado como verdade — o RETSYS só usa o id recebido para
    /// consultar o pagamento na API com o token da própria ótica. Se a assinatura secreta estiver configurada
    /// (MERCADOPAGO_WEBHOOK_SECRET), notificações com x-signature inválido são recusadas.
    /// </summary>
    [ApiController]
    [AllowAnonymous]
    [IgnoreAntiforgeryToken]
    public class WebhookMercadoPagoController : ControllerBase
    {
        private readonly ApplicationDbContext _db;
        private readonly ContextoTenant _tenant;
        private readonly ServicoCobrancas _cobrancas;
        private readonly ClienteMercadoPago _mp;
        private readonly ILogger<WebhookMercadoPagoController> _log;

        public WebhookMercadoPagoController(ApplicationDbContext db, ContextoTenant tenant, ServicoCobrancas cobrancas,
            ClienteMercadoPago mp, ILogger<WebhookMercadoPagoController> log)
        {
            _db = db;
            _tenant = tenant;
            _cobrancas = cobrancas;
            _mp = mp;
            _log = log;
        }

        [HttpPost("/api/webhooks/mercadopago")]
        public async Task<IActionResult> Receber([FromQuery] string? otica, CancellationToken ct)
        {
            JsonNode? corpo = null;
            try { corpo = await JsonNode.ParseAsync(Request.Body, cancellationToken: ct); } catch { /* corpo vazio/inválido */ }

            var tipo = (Request.Query["type"].FirstOrDefault() ?? Request.Query["topic"].FirstOrDefault() ?? corpo?["type"]?.ToString() ?? "").ToLowerInvariant();
            var dataId = Request.Query["data.id"].FirstOrDefault() ?? corpo?["data"]?["id"]?.ToString() ?? Request.Query["id"].FirstOrDefault();
            var userId = corpo?["user_id"]?.ToString();

            var segredo = _mp.Opcoes.WebhookSecret;
            var assinatura = Request.Headers["x-signature"].FirstOrDefault();
            if (segredo != null && assinatura != null
                && !ClienteMercadoPago.AssinaturaValida(assinatura, Request.Headers["x-request-id"].FirstOrDefault(), dataId, segredo))
            {
                _log.LogWarning("[Pagamentos] Webhook com assinatura inválida recusado (tipo {Tipo}, id {Id})", tipo, dataId);
                return Unauthorized();
            }

            if (string.IsNullOrWhiteSpace(dataId) || tipo is not ("payment" or "order")) return Ok();

            // Identifica a ótica: parâmetro da notification_url (pagamentos) ou conta do vendedor (orders da maquininha)
            ConfiguracaoLoja? cfg = null;
            using (_tenant.Elevar())
            {
                if (Guid.TryParse(otica, out var oticaId))
                    cfg = await _db.ConfiguracoesLoja.FirstOrDefaultAsync(c => c.OticaId == oticaId && c.MercadoPagoConectado, ct);
                if (cfg == null && !string.IsNullOrWhiteSpace(userId))
                    cfg = await _db.ConfiguracoesLoja.FirstOrDefaultAsync(c => c.MercadoPagoUserId == userId && c.MercadoPagoConectado, ct);
            }
            if (cfg == null) return Ok();

            // A partir daqui o processamento enxerga SOMENTE os dados desta ótica
            _tenant.Definir(Guid.Empty, "Webhook", cfg.OticaId, new[] { cfg.OticaId }, null, ignorarFiltros: false);

            try
            {
                var token = await _cobrancas.TokenDaOticaAsync(cfg, ct);
                var situacao = tipo == "order"
                    ? await _mp.ConsultarCobrancaMaquininhaAsync(token, dataId, ct)
                    : await _mp.ConsultarPagamentoAsync(token, dataId, ct);

                var cobrancaId = ServicoCobrancas.IdDaReferencia(situacao.ExternalReference);
                if (cobrancaId == null) return Ok();
                var cobranca = await _db.CobrancasPagamento.FirstOrDefaultAsync(c => c.Id == cobrancaId, ct);
                if (cobranca == null || cobranca.Status != StatusCobranca.Pendente) return Ok();

                await _cobrancas.AplicarSituacaoAsync(cobranca, situacao, ct);
                _log.LogInformation("[Pagamentos] Webhook {Tipo} {Id}: cobrança {Cobranca} → {Status}", tipo, dataId, cobranca.Id, cobranca.Status);
            }
            catch (Exception ex) when (ex is ErroMercadoPago or ErroCobranca)
            {
                // 200 mesmo assim: o worker de cobranças consulta de novo e o Mercado Pago não fica reenviando
                _log.LogWarning(ex, "[Pagamentos] Falha ao processar webhook {Tipo} {Id}", tipo, dataId);
            }
            return Ok();
        }
    }
}
