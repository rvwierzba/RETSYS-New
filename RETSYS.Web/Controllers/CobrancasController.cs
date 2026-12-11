using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using RETSYS.Domain.Entities;
using RETSYS.Infrastructure.Data;
using RETSYS.Web.Infrastructure;
using RETSYS.Web.Services.Pagamentos;
using RETSYS.Web.Services.WhatsApp;

namespace RETSYS.Web.Controllers
{
    /// <summary>
    /// API das cobranças eletrônicas usada pelas telas (modal "Cobrar"): OS, carnê, caixa, entrega e venda balcão.
    /// Qualquer perfil da loja pode cobrar; estorno é só da gestão. Isolamento por ótica pelos filtros globais.
    /// </summary>
    public class CobrancasController : TenantController
    {
        private readonly ApplicationDbContext _context;
        private readonly ServicoCobrancas _cobrancas;
        private readonly IMemoryCache _cache;

        public CobrancasController(ApplicationDbContext context, ServicoCobrancas cobrancas, IMemoryCache cache)
        {
            _context = context;
            _cobrancas = cobrancas;
            _cache = cache;
        }

        private string UrlBase => $"https://{Request.Host}";
        private Guid? UsuarioId => Guid.TryParse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var id) ? id : null;

        [HttpGet("/api/cobrancas/meios")]
        public async Task<IActionResult> Meios()
        {
            var oticaId = ObterOticaId();
            var cfg = await _context.ConfiguracoesLoja.AsNoTracking().FirstOrDefaultAsync(c => c.OticaId == oticaId);
            return Ok(ServicoCobrancas.MeiosDisponiveis(cfg));
        }

        [HttpPost("/api/cobrancas")]
        public async Task<IActionResult> Criar([FromBody] PedidoCobranca pedido, CancellationToken ct)
        {
            try
            {
                var c = await _cobrancas.CriarAsync(ObterOticaId(), UsuarioId, pedido, UrlBase, ct);
                return Ok(await DtoAsync(c));
            }
            catch (ErroCobranca ex) { return BadRequest(new { mensagem = ex.Message }); }
            catch (ErroMercadoPago ex) { return StatusCode(502, new { mensagem = ex.Message }); }
        }

        [HttpGet("/api/cobrancas/{id:guid}")]
        public async Task<IActionResult> Situacao(Guid id, CancellationToken ct)
        {
            var c = await _context.CobrancasPagamento.FirstOrDefaultAsync(x => x.Id == id, ct);
            if (c == null) return NotFound();

            // A tela consulta a cada 3s; o provedor é consultado no máximo a cada 5s por cobrança
            if (c.Status == StatusCobranca.Pendente && c.Provedor == ProvedoresPagamento.MercadoPago
                && !_cache.TryGetValue($"cobranca:{id}", out _))
            {
                _cache.Set($"cobranca:{id}", true, TimeSpan.FromSeconds(5));
                await _cobrancas.AtualizarAsync(c, ct);
            }
            return Ok(await DtoAsync(c));
        }

        [HttpGet("/api/cobrancas")]
        public async Task<IActionResult> Listar([FromQuery] Guid? ordemServicoId, [FromQuery] Guid? parcelaId)
        {
            var q = _context.CobrancasPagamento.AsNoTracking().AsQueryable();
            if (ordemServicoId.HasValue) q = q.Where(c => c.OrdemServicoId == ordemServicoId);
            if (parcelaId.HasValue) q = q.Where(c => c.ParcelaId == parcelaId);
            if (!ordemServicoId.HasValue && !parcelaId.HasValue) q = q.Where(c => c.CriadoEm >= DateTime.UtcNow.AddDays(-30));
            var lista = await q.OrderByDescending(c => c.CriadoEm).Take(100).ToListAsync();
            return Ok(lista.Select(Resumo));
        }

        [HttpPost("/api/cobrancas/{id:guid}/confirmar")]
        public Task<IActionResult> Confirmar(Guid id, CancellationToken ct) => Acao(id, c => _cobrancas.ConfirmarManualAsync(c, ct));

        [HttpPost("/api/cobrancas/{id:guid}/cancelar")]
        public Task<IActionResult> Cancelar(Guid id, CancellationToken ct) => Acao(id, c => _cobrancas.CancelarAsync(c, ct));

        [HttpPost("/api/cobrancas/{id:guid}/estornar")]
        [Authorize(Policy = Politicas.Gestao)]
        public Task<IActionResult> Estornar(Guid id, CancellationToken ct) => Acao(id, c => _cobrancas.EstornarAsync(c, ct));

        /// <summary>Mensagem pronta para o WhatsApp do cliente com o link ou o Pix copia e cola.</summary>
        [HttpGet("/api/cobrancas/{id:guid}/whatsapp")]
        public async Task<IActionResult> WhatsApp(Guid id)
        {
            var c = await _context.CobrancasPagamento.Include(x => x.OrdemServico).ThenInclude(o => o!.Cliente)
                .FirstOrDefaultAsync(x => x.Id == id);
            if (c == null) return NotFound();
            var cfg = await _context.ConfiguracoesLoja.AsNoTracking().FirstOrDefaultAsync(x => x.OticaId == c.OticaId);
            var nome = c.OrdemServico?.Cliente?.Nome?.Split(' ')[0] ?? "";
            var loja = cfg?.NomeLoja ?? "ótica";
            var texto = c.Meio == MeiosCobranca.Link
                ? $"Olá{(nome != "" ? ", " + nome : "")}! Segue o link para pagamento de {c.Descricao} na {loja}, no valor de R$ {c.Valor:N2}. Aceita Pix e cartão em até {cfg?.MercadoPagoParcelasMaximas ?? 12}x:\n{c.LinkPagamento}"
                : $"Olá{(nome != "" ? ", " + nome : "")}! Segue o Pix copia e cola para pagamento de {c.Descricao} na {loja} (R$ {c.Valor:N2}):\n{c.PixCopiaECola}";
            var telefone = TelefoneWhatsApp.Normalizar(c.OrdemServico?.Cliente?.Telefone);
            return Ok(new { texto, telefone, url = string.IsNullOrEmpty(telefone) ? null : TelefoneWhatsApp.LinkManual(telefone, texto) });
        }

        private async Task<IActionResult> Acao(Guid id, Func<CobrancaPagamento, Task> acao)
        {
            var c = await _context.CobrancasPagamento.FirstOrDefaultAsync(x => x.Id == id);
            if (c == null) return NotFound();
            try
            {
                await acao(c);
                return Ok(await DtoAsync(c));
            }
            catch (ErroCobranca ex) { return BadRequest(new { mensagem = ex.Message }); }
            catch (ErroMercadoPago ex) { return StatusCode(502, new { mensagem = ex.Message }); }
        }

        private async Task<object> DtoAsync(CobrancaPagamento c)
        {
            decimal? saldoOs = null;
            if (c.OrdemServicoId.HasValue)
                saldoOs = await _context.OsFinanceiros.Where(f => f.OsId == c.OrdemServicoId).Select(f => (decimal?)f.ValorRestante).FirstOrDefaultAsync();
            return new
            {
                id = c.Id,
                alvo = c.Alvo,
                meio = c.Meio,
                provedor = c.Provedor,
                status = c.Status,
                valor = c.Valor,
                valorPago = c.ValorPago,
                descricao = c.Descricao,
                pixCopiaECola = c.PixCopiaECola,
                qrCodeBase64 = c.QrCodeBase64,
                linkPagamento = c.LinkPagamento,
                terminalId = c.TerminalId,
                expiraEm = c.ExpiraEm,
                aprovadaEm = c.AprovadaEm,
                tipoPagamento = c.TipoPagamento,
                bandeira = c.Bandeira,
                parcelas = c.Parcelas,
                codigoAutorizacao = c.CodigoAutorizacao,
                nsu = c.Nsu,
                ultimosDigitos = c.UltimosDigitos,
                detalhe = c.GatewayStatusDetalhe,
                erro = c.UltimoErro,
                confirmacaoManual = c.Provedor == ProvedoresPagamento.PixChave,
                saldoOs
            };
        }

        private static object Resumo(CobrancaPagamento c) => new
        {
            id = c.Id, alvo = c.Alvo, meio = c.Meio, provedor = c.Provedor, status = c.Status, valor = c.Valor,
            valorPago = c.ValorPago, descricao = c.Descricao, criadoEm = c.CriadoEm, aprovadaEm = c.AprovadaEm,
            tipoPagamento = c.TipoPagamento, bandeira = c.Bandeira, parcelas = c.Parcelas, codigoAutorizacao = c.CodigoAutorizacao,
            nsu = c.Nsu, ordemServicoId = c.OrdemServicoId, parcelaId = c.ParcelaId, vendaBalcaoId = c.VendaBalcaoId
        };
    }
}
