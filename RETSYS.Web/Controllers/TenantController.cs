using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using RETSYS.Infrastructure.Data;
using RETSYS.Domain.Entities;
using RETSYS.Domain.Enums;
using RETSYS.Infrastructure.Tenancy;

namespace RETSYS.Web.Controllers
{
    /// <summary>
    /// Controller base para todos os controllers que operam em contexto multi-tenant (por Ótica).
    /// Centraliza a leitura do OticaId:
    /// - Admin e Vendedores: SEMPRE obtido pelo vínculo direto do usuário logado (Usuario.OticaId).
    /// - Dono: Pode alternar entre as lojas da sua rede (Matriz e Filiais vinculadas).
    /// - Sistema (perfil teste/Deus): Pode selecionar livremente qualquer Ótica via Seletor de Sessão.
    /// </summary>
    [Authorize]
    public abstract class TenantController : Controller
    {
        protected bool EhSistema()
        {
            var perfilClaim = User.FindFirst(ClaimTypes.Role)?.Value ?? "";
            return string.Equals(perfilClaim, nameof(PerfilUsuario.Sistema), StringComparison.OrdinalIgnoreCase)
                || string.Equals(perfilClaim, "SISTEMA", StringComparison.OrdinalIgnoreCase)
                || User.IsInRole("Sistema");
        }

        protected bool EhDono()
        {
            var perfilClaim = User.FindFirst(ClaimTypes.Role)?.Value ?? "";
            return string.Equals(perfilClaim, nameof(PerfilUsuario.Dono), StringComparison.OrdinalIgnoreCase)
                || string.Equals(perfilClaim, "DONO", StringComparison.OrdinalIgnoreCase)
                || string.Equals(perfilClaim, "Proprietario", StringComparison.OrdinalIgnoreCase)
                || User.IsInRole("Dono");
        }

        protected bool EhAdministrador()
        {
            var perfilClaim = User.FindFirst(ClaimTypes.Role)?.Value ?? "";
            return string.Equals(perfilClaim, nameof(PerfilUsuario.Admin), StringComparison.OrdinalIgnoreCase)
                || string.Equals(perfilClaim, "ADMIN", StringComparison.OrdinalIgnoreCase)
                || string.Equals(perfilClaim, nameof(PerfilUsuario.Dono), StringComparison.OrdinalIgnoreCase)
                || string.Equals(perfilClaim, "DONO", StringComparison.OrdinalIgnoreCase)
                || string.Equals(perfilClaim, "GERENTE", StringComparison.OrdinalIgnoreCase)
                || string.Equals(perfilClaim, "Gerente", StringComparison.OrdinalIgnoreCase)
                || string.Equals(perfilClaim, nameof(PerfilUsuario.Sistema), StringComparison.OrdinalIgnoreCase)
                || string.Equals(perfilClaim, "SISTEMA", StringComparison.OrdinalIgnoreCase)
                || User.IsInRole("Admin")
                || User.IsInRole("Administrador")
                || User.IsInRole("Dono")
                || User.IsInRole("Gerente")
                || User.IsInRole("Sistema");
        }

        /// <summary>
        /// Contexto de isolamento resolvido pelo ResolvedorTenantMiddleware (a partir do banco, 1x por request).
        /// </summary>
        protected ContextoTenant Tenant => HttpContext.RequestServices.GetRequiredService<ContextoTenant>();

        /// <summary>
        /// Ótica ativa do usuário (resolvida no middleware):
        /// - SISTEMA: a escolhida no seletor (sessão) ou a do seu cadastro.
        /// - DONO: a escolhida no seletor se for da sua rede; senão a do seu cadastro.
        /// - ADMIN e VENDEDOR: SEMPRE a ótica do seu cadastro (Usuario.OticaId).
        /// Guid.Empty quando não há usuário/vínculo — nunca há fallback para "outra" ótica.
        /// </summary>
        protected Guid ObterOticaId() => Tenant.OticaAtivaId;

        /// <summary>
        /// Lojas que o usuário logado pode consultar/gravar:
        /// - Sistema: todas as óticas.
        /// - Dono: Matriz + Filiais da sua rede.
        /// - Admin e Vendedor: somente a própria loja.
        /// É exatamente o mesmo conjunto aplicado pelos filtros globais do EF.
        /// </summary>
        protected List<Guid> ObterOticasPermitidas(ApplicationDbContext context)
        {
            if (EhSistema())
            {
                return context.Oticas.IgnoreQueryFilters().AsNoTracking().Select(o => o.Id).ToList();
            }
            return Tenant.OticasPermitidas.ToList();
        }

        /// <summary>
        /// Resolve o filtro de loja vindo da tela (?lojaId=):
        /// - lojaId informado e permitido: somente aquela loja.
        /// - lojaId vazio: a rede da loja ativa para Dono/Sistema; a loja ativa para os demais.
        /// - lojaId de loja não permitida: ignorado (loja ativa).
        /// </summary>
        protected List<Guid> ResolverFiltroLojas(Guid? lojaId, ApplicationDbContext context)
        {
            var oticaId = ObterOticaId();
            var permitidas = ObterOticasPermitidas(context);

            if (lojaId.HasValue && lojaId.Value != Guid.Empty)
            {
                return permitidas.Contains(lojaId.Value) ? new List<Guid> { lojaId.Value } : new List<Guid> { oticaId };
            }

            if (EhSistema() || EhDono())
            {
                return ObterIdsOticasDaRede(oticaId, context);
            }

            return new List<Guid> { oticaId };
        }

        /// <summary>
        /// Obtém o OticaId cadastrado diretamente no registro do usuário logado.
        /// </summary>
        protected Guid ObterOticaUsuarioLogado(ApplicationDbContext context)
        {
            var usuarioIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var emailClaim = User.FindFirst(ClaimTypes.Email)?.Value;

            Usuario? usuario = null;

            if (Guid.TryParse(usuarioIdClaim, out var usuarioId))
            {
                usuario = context.Usuarios.AsNoTracking().FirstOrDefault(u => u.Id == usuarioId);
            }

            if (usuario == null && !string.IsNullOrWhiteSpace(emailClaim))
            {
                usuario = context.Usuarios.AsNoTracking().FirstOrDefault(u => u.Email.ToLower() == emailClaim.ToLower());
            }

            if (usuario != null && usuario.OticaId != Guid.Empty)
            {
                return usuario.OticaId;
            }

            return Guid.Empty;
        }

        /// <summary>
        /// Obtém o ID da Matriz da ótica informada. Se a ótica for uma filial, retorna o MatrizId.
        /// Se a ótica for matriz ou única, retorna seu próprio ID.
        /// Útil para compartilhamento de tabelas de preços de lentes e catálogo de rede.
        /// </summary>
        protected Guid ObterMatrizIdEfetivo(Guid oticaId, ApplicationDbContext? context)
        {
            if (oticaId == Guid.Empty || context == null) return oticaId;

            var otica = context.Oticas.AsNoTracking().FirstOrDefault(o => o.Id == oticaId);
            if (otica != null && otica.MatrizId.HasValue && otica.MatrizId.Value != Guid.Empty)
            {
                return otica.MatrizId.Value;
            }

            return oticaId;
        }

        /// <summary>
        /// Retorna a lista de IDs de todas as óticas pertencentes à mesma rede da ótica informada (Matriz + Filiais).
        /// </summary>
        protected List<Guid> ObterIdsOticasDaRede(Guid oticaId, ApplicationDbContext context)
        {
            if (oticaId == Guid.Empty) return new List<Guid>();

            var matrizId = ObterMatrizIdEfetivo(oticaId, context);

            var ids = context.Oticas
                .AsNoTracking()
                .Where(o => o.Id == matrizId || o.MatrizId == matrizId)
                .Select(o => o.Id)
                .ToList();

            if (!ids.Contains(oticaId)) ids.Add(oticaId);
            return ids;
        }
    }
}


