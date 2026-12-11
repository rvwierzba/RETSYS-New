using Microsoft.AspNetCore.Authorization;
using RETSYS.Domain.Enums;

namespace RETSYS.Web.Infrastructure
{
    /// <summary>
    /// Políticas de autorização por perfil (ver docs/perfis-e-permissoes.md).
    ///
    ///  Sistema  → suporte da plataforma: todas as óticas, cria óticas.
    ///  Dono     → proprietário da rede: tudo do gestor em TODAS as lojas da rede (matriz + filiais).
    ///  Admin    → GESTOR da loja: equipe, preços, catálogo, caixa, comissões, configurações, WhatsApp.
    ///  Vendedor → balcão: clientes, OS, PDV, receitas, CRM, laboratório, recebimento de parcelas.
    ///
    /// Uso: [Authorize(Policy = Politicas.Gestao)] no controller/action. A negação devolve 403 (APIs)
    /// ou redireciona com mensagem (telas) — ver Program.cs (OnRedirectToAccessDenied).
    /// </summary>
    public static class Politicas
    {
        /// <summary>Gestor da loja, Dono da rede ou Sistema.</summary>
        public const string Gestao = "Gestao";

        /// <summary>Somente o perfil Sistema (plataforma).</summary>
        public const string Sistema = "Sistema";

        public static readonly string[] PerfisGestao =
        {
            nameof(PerfilUsuario.Admin), nameof(PerfilUsuario.Dono), nameof(PerfilUsuario.Sistema)
        };

        public static void Registrar(AuthorizationOptions opcoes)
        {
            opcoes.AddPolicy(Gestao, p => p.RequireAuthenticatedUser().RequireRole(PerfisGestao));
            opcoes.AddPolicy(Sistema, p => p.RequireAuthenticatedUser().RequireRole(nameof(PerfilUsuario.Sistema)));
        }
    }
}
