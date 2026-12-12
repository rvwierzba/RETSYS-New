using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using InertiaCore;
using RETSYS.Infrastructure.Data;
using RETSYS.Domain.Entities;
using RETSYS.Domain.Enums;
using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using System.Collections.Generic;

using RETSYS.Web.Infrastructure;

namespace RETSYS.Web.Controllers
{
    public class DashboardController : TenantController
    {
        private readonly ApplicationDbContext _context;

        public DashboardController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet("/dashboard")]
        public async Task<IActionResult> Index([FromQuery] int? mes, [FromQuery] int? ano)
        {
            var oticaId = ObterOticaId();

            var emailUsuario = User.FindFirst(ClaimTypes.Email)?.Value;
            var usuarioLogado = await _context.Usuarios
                .FirstOrDefaultAsync(u => u.Email == emailUsuario && u.Ativo);

            if (usuarioLogado == null)
            {
                return Redirect("/login");
            }

            bool isAdmin = EhAdministrador() || usuarioLogado.Perfil == PerfilUsuario.Admin || usuarioLogado.Perfil == PerfilUsuario.Dono || usuarioLogado.Perfil == PerfilUsuario.Sistema;
            Guid? vendedorIdFiltro = isAdmin ? null : usuarioLogado.Id;

            int mesFiltro = mes ?? DataBrasil.Hoje.Month;
            int anoFiltro = ano ?? DataBrasil.Hoje.Year;
            DateTime hoje = DataBrasil.Hoje;
            DateTime inicioHojeBr = DataBrasil.InicioDoDia(hoje);
            DateTime fimHojeBr = DataBrasil.InicioDoDia(hoje.AddDays(1));

            DateTime inicioMes = DataBrasil.InicioDoDia(new DateTime(anoFiltro, mesFiltro, 1));
            DateTime fimMes = DataBrasil.InicioDoDia(new DateTime(anoFiltro, mesFiltro, 1).AddMonths(1));

            // Base query por Ótica (Tenant único)
            var baseQueryOs = _context.OrdensServico.Where(os => os.OticaId == oticaId && os.Ativo);

            // OS Emitidas Hoje
            var queryOsHoje = baseQueryOs.Where(os => os.DataEntrada >= inicioHojeBr && os.DataEntrada < fimHojeBr && os.Status != "CANCELADO" && os.Status != "CANCELADA");
            if (!isAdmin) queryOsHoje = queryOsHoje.Where(os => os.VendedorId == vendedorIdFiltro);
            int osHojeCount = await queryOsHoje.CountAsync();

            // Valor Faturado Hoje (soma valor_total_liquido das OS do dia)
            var faturadoHoje = await queryOsHoje
                .Include(os => os.Financeiro)
                .SumAsync(os => os.Financeiro != null ? os.Financeiro.ValorTotalLiquido : 0);

            // OS prontas aguardando retirada (Status: PRONTO)
            var queryProntas = baseQueryOs.Where(os => os.Status == "PRONTA" || os.Status == "PRONTO");
            if (!isAdmin) queryProntas = queryProntas.Where(os => os.VendedorId == vendedorIdFiltro);
            int osProntasCount = await queryProntas.CountAsync();

            // Alerta de Lentes não pedidas
            var queryLentesNaoPedidas = baseQueryOs
                .Include(os => os.Financeiro)
                .Where(os => os.Status != "CANCELADO" 
                       && os.Status != "CANCELADA"
                       && !os.LentePedida
                       && ((os.Financeiro != null && os.Financeiro.ValorLente > 0) || !string.IsNullOrEmpty(os.LenteDescricaoManual)));

            if (!isAdmin) queryLentesNaoPedidas = queryLentesNaoPedidas.Where(os => os.VendedorId == vendedorIdFiltro);

            int osLentesNaoPedidasCount = await queryLentesNaoPedidas.CountAsync();

            DateTime dataLimite1Dia = hoje.AddDays(-1);
            int osLentesNaoPedidasCriticas = await queryLentesNaoPedidas
                .Where(os => os.DataEntrada <= DateTime.SpecifyKind(dataLimite1Dia, DateTimeKind.Utc))
                .CountAsync();

            // UNIFICAÇÃO DE ATRASOS: "Serviços atrasados"
            var queryServicosAtrasados = baseQueryOs
                .Where(os => os.DataPrevistaEntrega < DateTime.SpecifyKind(hoje, DateTimeKind.Utc) && os.Status != "ENTREGUE" && os.Status != "CANCELADO" && os.Status != "CANCELADA");
            if (!isAdmin) queryServicosAtrasados = queryServicosAtrasados.Where(os => os.VendedorId == vendedorIdFiltro);
            int osServicosAtrasadosCount = await queryServicosAtrasados.CountAsync();

            // CARD DINÂMICO DE COMISSÃO (Respeita o mês e ano do filtro)
            string periodoFiltro = $"{anoFiltro:D4}-{mesFiltro:D2}";

            var queryComissaoMes = _context.Comissoes
                .Include(c => c.OrdemServico)
                .Where(c => c.PeriodoReferencia == periodoFiltro 
                         && (c.Status == "PENDENTE" || c.Status == "PAGO" || c.Status == "FECHADO")
                         && c.OrdemServico.OticaId == oticaId); 

            if (!isAdmin)
            {
                queryComissaoMes = queryComissaoMes.Where(c => c.VendedorId == vendedorIdFiltro);
            }

            decimal comissaoMesTotal = await queryComissaoMes.SumAsync(c => c.ValorComissao);

            // Gráfico 30 dias
            var dataLimite30Dias = hoje.AddDays(-30);
            var queryGrafico = baseQueryOs
                .Include(os => os.Financeiro)
                .Where(os => os.DataEntrada >= DateTime.SpecifyKind(dataLimite30Dias, DateTimeKind.Utc) && os.DataEntrada < DateTime.SpecifyKind(hoje.AddDays(1), DateTimeKind.Utc) && os.Status != "CANCELADO" && os.Status != "CANCELADA");
            
            if (!isAdmin) queryGrafico = queryGrafico.Where(os => os.VendedorId == vendedorIdFiltro);

            var faturamentoUltimos30DiasRaw = await queryGrafico
                .GroupBy(os => os.DataEntrada.Date)
                .Select(g => new
                {
                    Data = g.Key,
                    Valor = g.Sum(os => os.Financeiro != null ? os.Financeiro.ValorTotalLiquido : 0)
                })
                .OrderBy(g => g.Data)
                .ToListAsync();

            var faturamentoUltimos30Dias = faturamentoUltimos30DiasRaw
                .Select(g => new
                {
                    Data = g.Data.ToString("yyyy-MM-dd"),
                    g.Valor
                })
                .ToList();

            var queryUltimas5 = baseQueryOs
                .Include(os => os.Cliente)
                .Include(os => os.Financeiro)
                .OrderByDescending(os => os.DataEntrada);

            var queryUltimas5Filtrada = isAdmin ? queryUltimas5 : queryUltimas5.Where(os => os.VendedorId == vendedorIdFiltro);

            var ultimas5OS = await queryUltimas5Filtrada
                .Take(5)
                .Select(os => new
                {
                    os.NumeroOS,
                    ClienteNome = os.Cliente != null ? os.Cliente.Nome : "Não informado",
                    os.Status,
                    Valor = os.Financeiro != null ? os.Financeiro.ValorTotalLiquido : 0,
                    DataEntrada = os.DataEntrada.ToString("dd/MM/yyyy")
                })
                .ToListAsync();

            var armacoesEstoqueBaixo = new List<EstoqueBaixoDto>();
            if (isAdmin)
            {
                armacoesEstoqueBaixo = await _context.Armacoes
                    .Where(a => a.OticaId == oticaId && a.QuantidadeEstoque < 3 && a.Ativo)
                    .Select(a => new EstoqueBaixoDto 
                    { 
                        ModeloReferencia = a.ModeloReferencia, 
                        QuantidadeEstoque = a.QuantidadeEstoque 
                    })
                    .ToListAsync();
            }

            var queryAlertasVencidos = baseQueryOs
                .Include(os => os.Cliente)
                .Where(os => os.DataPrevistaEntrega < DateTime.SpecifyKind(hoje, DateTimeKind.Utc) && os.Status != "ENTREGUE" && os.Status != "CANCELADO" && os.Status != "CANCELADA");

            if (!isAdmin) queryAlertasVencidos = queryAlertasVencidos.Where(os => os.VendedorId == vendedorIdFiltro);

            var osVencidasAlertasRaw = await queryAlertasVencidos
                .Select(os => new { os.NumeroOS, ClienteNome = os.Cliente != null ? os.Cliente.Nome : "Não informado", os.DataPrevistaEntrega })
                .ToListAsync();

            var osVencidasAlertas = osVencidasAlertasRaw
                .Select(os => new { os.NumeroOS, os.ClienteNome, DiasAtraso = (hoje - os.DataPrevistaEntrega.Date).Days })
                .ToList();

            var queryTotalFaturado = baseQueryOs
                .Include(os => os.Financeiro)
                .Where(os => os.DataEntrada >= inicioMes && os.DataEntrada < fimMes && os.Status != "CANCELADO" && os.Status != "CANCELADA");

            if (!isAdmin) queryTotalFaturado = queryTotalFaturado.Where(os => os.VendedorId == vendedorIdFiltro);

            var totalFaturadoMensal = await queryTotalFaturado.SumAsync(os => os.Financeiro != null ? os.Financeiro.ValorTotalLiquido : 0);
            var totalOSMensal = await queryTotalFaturado.CountAsync();

            var rankingVendedores = new List<VendedorRankingDto>();
            var faturamentoPorLoja = new List<FaturamentoLojaDto>();

            if (isAdmin)
            {
                rankingVendedores = await baseQueryOs
                    .Include(os => os.Vendedor)
                    .Include(os => os.Financeiro)
                    .Where(os => os.DataEntrada >= inicioMes && os.DataEntrada < fimMes && os.Status != "CANCELADO" && os.Status != "CANCELADA")
                    .GroupBy(os => os.Vendedor != null ? os.Vendedor.Nome : "Sem Vendedor")
                    .Select(g => new VendedorRankingDto { VendedorNome = g.Key, TotalVendas = g.Sum(os => os.Financeiro != null ? os.Financeiro.ValorTotalLiquido : 0), QuantidadeOS = g.Count() })
                    .OrderByDescending(v => v.TotalVendas)
                    .ToListAsync();
            }

            return Inertia.Render("Dashboard/Index", new
            {
                PerfilUsuario = usuarioLogado.Perfil.ToString(),
                IsAdmin = isAdmin,
                
                ResumoHoje = new {
                    OsHoje = osHojeCount,
                    FaturadoHoje = faturadoHoje,
                    OsProntas = osProntasCount,
                    ServicosAtrasados = osServicosAtrasadosCount,
                    LentesNaoPedidas = osLentesNaoPedidasCount,
                    LentesNaoPedidasCriticas = osLentesNaoPedidasCriticas,
                    ComissaoMesTotal = comissaoMesTotal
                },

                MinhaComissaoMes = comissaoMesTotal,

                FaturamentoGrafico = faturamentoUltimos30Dias,
                UltimasOS = ultimas5OS,
                AlertasEstoque = armacoesEstoqueBaixo,
                AlertasEntregasVencidas = osVencidasAlertas,

                MesFiltro = mesFiltro,
                AnoFiltro = anoFiltro,
                TotalFaturadoMensal = totalFaturadoMensal,
                TotalOSMensal = totalOSMensal,
                RankingVendedores = rankingVendedores
            });
        }
    }

    public class VendedorRankingDto
    {
        public string VendedorNome { get; set; } = string.Empty;
        public decimal TotalVendas { get; set; }
        public int QuantidadeOS { get; set; }
    }

    public class FaturamentoLojaDto
    {
        public string Loja { get; set; } = string.Empty;
        public decimal Total { get; set; }
    }

    public class EstoqueBaixoDto
    {
        public string ModeloReferencia { get; set; } = string.Empty;
        public int QuantidadeEstoque { get; set; }
    }
}
