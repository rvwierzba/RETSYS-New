using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;
using RETSYS.Domain.Entities;
using RETSYS.Domain.Enums;
using RETSYS.Infrastructure.Data;
using RETSYS.Infrastructure.Tenancy;

namespace RETSYS.Web.Infrastructure
{
    /// <summary>
    /// Dados do usuário logado resolvidos pelo <see cref="ResolvedorTenantMiddleware"/> (HttpContext.Items).
    /// </summary>
    public sealed record UsuarioResolvido(
        Guid Id,
        string Nome,
        string? FotoUrl,
        PerfilUsuario Perfil,
        Guid OticaAtivaId,
        string NomeOticaAtiva,
        IReadOnlyList<(Guid Id, string Nome)> OticasSelecionaveis);

    /// <summary>
    /// Primeira camada do isolamento: resolve, UMA vez por requisição e a partir do BANCO (não do cookie),
    /// quem é o usuário, seu perfil, a loja ativa e as lojas permitidas, e grava isso no <see cref="ContextoTenant"/>
    /// usado pelos filtros globais do EF.
    ///
    /// Também:
    ///  - desloga na hora usuários desativados/excluídos (o cookie dura 8h, a desativação não espera);
    ///  - reemite o cookie se o perfil ou a loja do usuário mudou (promoção, rebaixamento, transferência),
    ///    para que [Authorize(Policy)] e as checagens de perfil usem sempre o valor atual.
    /// </summary>
    public sealed class ResolvedorTenantMiddleware
    {
        public const string ChaveItem = "RETSYS:UsuarioResolvido";
        private readonly RequestDelegate _next;

        public ResolvedorTenantMiddleware(RequestDelegate next) => _next = next;

        public async Task InvokeAsync(HttpContext context, ContextoTenant tenant, ApplicationDbContext db)
        {
            if (context.User?.Identity?.IsAuthenticated != true)
            {
                tenant.Bloquear();
                await _next(context);
                return;
            }

            Usuario? usuario = null;
            if (Guid.TryParse(context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var usuarioId))
            {
                usuario = await db.Usuarios.IgnoreQueryFilters().AsNoTracking().FirstOrDefaultAsync(u => u.Id == usuarioId);
            }

            if (usuario == null || !usuario.Ativo || usuario.OticaId == Guid.Empty)
            {
                await EncerrarSessaoAsync(context);
                return;
            }

            if (ClaimsDesatualizadas(context.User, usuario))
            {
                var principal = AutenticacaoClaims.CriarPrincipal(usuario, null);
                await context.SignInAsync("Cookies", principal);
                context.User = principal;
            }

            var resolvido = await ResolverAsync(context, db, usuario);
            var (oticaAtiva, permitidas, matrizAtiva) = resolvido.Escopo;

            tenant.Definir(
                usuario.Id,
                usuario.Perfil.ToString(),
                oticaAtiva,
                permitidas,
                matrizAtiva,
                ignorarFiltros: usuario.Perfil == PerfilUsuario.Sistema);

            context.Items[ChaveItem] = resolvido.Usuario;
            await _next(context);
        }

        private static bool ClaimsDesatualizadas(ClaimsPrincipal user, Usuario usuario)
        {
            var perfil = user.FindFirst(ClaimTypes.Role)?.Value;
            var otica = user.FindFirst("OticaId")?.Value;
            return !string.Equals(perfil, usuario.Perfil.ToString(), StringComparison.Ordinal)
                || !string.Equals(otica, usuario.OticaId.ToString(), StringComparison.OrdinalIgnoreCase);
        }

        private static async Task<(UsuarioResolvido Usuario, (Guid, List<Guid>, Guid?) Escopo)> ResolverAsync(
            HttpContext context, ApplicationDbContext db, Usuario usuario)
        {
            var oticas = db.Oticas.IgnoreQueryFilters().AsNoTracking();
            var oticaUsuario = await oticas.FirstOrDefaultAsync(o => o.Id == usuario.OticaId);
            Guid.TryParse(context.Session.GetString("OticaAtivaId"), out var oticaSessao);

            Guid oticaAtiva = usuario.OticaId;
            List<Guid> permitidas;
            List<(Guid Id, string Nome)> selecionaveis = new();

            switch (usuario.Perfil)
            {
                case PerfilUsuario.Sistema:
                {
                    // Plataforma: escolhe qualquer ótica no seletor (os filtros ficam desligados)
                    var todas = await oticas.OrderBy(o => o.Nome).Select(o => new { o.Id, o.Nome }).ToListAsync();
                    if (oticaSessao != Guid.Empty && todas.Any(o => o.Id == oticaSessao)) oticaAtiva = oticaSessao;
                    else if (oticaUsuario == null) oticaAtiva = todas.Select(o => o.Id).FirstOrDefault();
                    permitidas = todas.Select(o => o.Id).ToList();
                    selecionaveis = todas.Select(o => (o.Id, o.Nome)).ToList();
                    break;
                }
                case PerfilUsuario.Dono:
                {
                    // Proprietário: matriz + filiais da SUA rede
                    var matrizId = oticaUsuario?.MatrizId is Guid m && m != Guid.Empty ? m : usuario.OticaId;
                    var rede = await oticas.Where(o => o.Id == matrizId || o.MatrizId == matrizId)
                        .OrderBy(o => o.Nome).Select(o => new { o.Id, o.Nome }).ToListAsync();
                    if (oticaSessao != Guid.Empty && rede.Any(o => o.Id == oticaSessao)) oticaAtiva = oticaSessao;
                    permitidas = rede.Select(o => o.Id).ToList();
                    if (!permitidas.Contains(usuario.OticaId)) permitidas.Add(usuario.OticaId);
                    if (rede.Count > 1) selecionaveis = rede.Select(o => (o.Id, o.Nome)).ToList();
                    break;
                }
                default:
                    // Admin (gestor da loja) e Vendedor: presos à própria loja, a sessão é ignorada
                    permitidas = new List<Guid> { usuario.OticaId };
                    break;
            }

            var ativa = oticaAtiva == usuario.OticaId ? oticaUsuario : await oticas.FirstOrDefaultAsync(o => o.Id == oticaAtiva);
            var matrizAtiva = ativa?.MatrizId;

            var resolvido = new UsuarioResolvido(
                usuario.Id,
                usuario.Nome,
                usuario.FotoUrl,
                usuario.Perfil,
                oticaAtiva,
                ativa?.Nome ?? "Ótica",
                selecionaveis);

            return (resolvido, (oticaAtiva, permitidas, matrizAtiva));
        }

        private static async Task EncerrarSessaoAsync(HttpContext context)
        {
            context.Session.Clear();
            await context.SignOutAsync("Cookies");

            if (context.Request.Path.StartsWithSegments("/api"))
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                return;
            }

            context.Session.SetString("Flash:erro", "Sua sessão foi encerrada: o acesso foi desativado ou alterado. Entre novamente.");
            if (context.Request.Headers.ContainsKey("X-Inertia"))
            {
                context.Response.StatusCode = StatusCodes.Status409Conflict;
                context.Response.Headers["X-Inertia-Location"] = "/login";
                return;
            }
            context.Response.Redirect("/login");
        }
    }

    /// <summary>Monta os claims do cookie de autenticação (login e reemissão).</summary>
    public static class AutenticacaoClaims
    {
        public static ClaimsPrincipal CriarPrincipal(Usuario usuario, string? nomeOtica)
        {
            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, usuario.Id.ToString()),
                new(ClaimTypes.Name, usuario.Nome),
                new(ClaimTypes.Email, usuario.Email),
                new(ClaimTypes.Role, usuario.Perfil.ToString()),
                new("Filial", usuario.FilialLoja ?? string.Empty),
                new("OticaId", usuario.OticaId.ToString()),
                new("OticaNome", nomeOtica ?? usuario.Otica?.Nome ?? usuario.FilialLoja ?? string.Empty)
            };
            return new ClaimsPrincipal(new ClaimsIdentity(claims, "Cookies"));
        }
    }
}
