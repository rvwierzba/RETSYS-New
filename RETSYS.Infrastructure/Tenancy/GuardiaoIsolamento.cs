using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using RETSYS.Domain.Entities;
using RETSYS.Infrastructure.Data;

namespace RETSYS.Infrastructure.Tenancy
{
    /// <summary>
    /// Segunda camada do isolamento multi-ótica: roda dentro do SaveChanges, ANTES de qualquer SQL de escrita.
    ///
    /// Regras (todas avaliadas contra <see cref="ContextoTenant.OticasPermitidas"/>):
    ///  1. POSSE: todo registro inserido/alterado/excluído precisa pertencer a uma ótica permitida.
    ///     Para alterações/exclusões o OticaId GRAVADO NO BANCO também é conferido (impede "sequestrar"
    ///     um registro de outra loja trocando o OticaId ou anexando uma entidade montada a partir do request).
    ///  2. FILHOS (OsFinanceiro, Parcela, ItemVenda, LentePreco...): a posse é a do registro pai.
    ///  3. REFERÊNCIAS: toda chave estrangeira inserida/alterada precisa apontar para um registro visível ao
    ///     usuário pelos filtros globais (ex.: OS da loja A não pode receber Cliente/Armação/Vendedor da loja B).
    /// Qualquer violação lança <see cref="ViolacaoIsolamentoException"/> e nada é gravado.
    /// </summary>
    internal sealed class GuardiaoIsolamento
    {
        /// <summary>Entidades com coluna OticaId própria.</summary>
        private static readonly HashSet<Type> TiposDiretos = new()
        {
            typeof(Usuario), typeof(Marca), typeof(Armacao), typeof(Lente), typeof(Cliente),
            typeof(ReceitaCliente), typeof(VendaBalcao), typeof(OrdemServico), typeof(ConfiguracaoLoja),
            typeof(OsAuditoriaLog), typeof(MensagemWhatsapp), typeof(CobrancaPagamento)
        };

        /// <summary>Entidades sem OticaId: a ótica vem do pai (FK, tipo do pai).</summary>
        private static readonly Dictionary<Type, (string Fk, Type Pai)> TiposFilhos = new()
        {
            [typeof(OsReceita)] = (nameof(OsReceita.OsId), typeof(OrdemServico)),
            [typeof(OsFinanceiro)] = (nameof(OsFinanceiro.OsId), typeof(OrdemServico)),
            [typeof(ParcelaPagamento)] = (nameof(ParcelaPagamento.OrdemServicoId), typeof(OrdemServico)),
            [typeof(Comissao)] = (nameof(Comissao.OrdemServicoId), typeof(OrdemServico)),
            [typeof(ItemVendaBalcao)] = (nameof(ItemVendaBalcao.VendaBalcaoId), typeof(VendaBalcao)),
            [typeof(LentePreco)] = (nameof(LentePreco.LenteId), typeof(Lente)),
            [typeof(FechamentoComissao)] = (nameof(FechamentoComissao.VendedorId), typeof(Usuario)),
        };

        private readonly ApplicationDbContext _db;
        private readonly ContextoTenant _tenant;

        public GuardiaoIsolamento(ApplicationDbContext db, ContextoTenant tenant)
        {
            _db = db;
            _tenant = tenant;
        }

        public void Validar()
        {
            var entradas = _db.ChangeTracker.Entries()
                .Where(e => e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)
                .ToList();
            if (entradas.Count == 0) return;

            // (tipo dono, id) cujo OticaId gravado no banco precisa ser conferido
            var posseNoBanco = new Dictionary<Type, HashSet<Guid>>();
            // (tipo filho, id) cujo FK do pai gravado no banco precisa ser conferido
            var paiNoBanco = new Dictionary<Type, HashSet<Guid>>();
            // (tipo referenciado, id) que precisa estar visível pelos filtros
            var referencias = new Dictionary<Type, HashSet<Guid>>();

            foreach (var entrada in entradas)
            {
                var tipo = entrada.Metadata.ClrType;

                if (tipo == typeof(Otica))
                {
                    ValidarOtica(entrada);
                    continue;
                }

                if (TiposDiretos.Contains(tipo))
                {
                    var oticaId = (Guid)entrada.Property("OticaId").CurrentValue!;
                    if (entrada.State != EntityState.Deleted) ExigirPermitida(oticaId, tipo, "gravar");
                    if (entrada.State != EntityState.Added) Adicionar(posseNoBanco, tipo, ObterId(entrada));
                }
                else if (TiposFilhos.TryGetValue(tipo, out var filho))
                {
                    var fkPai = entrada.Property(filho.Fk).CurrentValue as Guid?;
                    if (fkPai.HasValue) ResolverPaiAtual(filho.Pai, fkPai.Value, tipo, posseNoBanco);
                    if (entrada.State != EntityState.Added) Adicionar(paiNoBanco, tipo, ObterId(entrada));
                }
                else
                {
                    continue; // entidade sem vínculo com ótica (ex.: ConfiguracaoComissao legado)
                }

                if (entrada.State != EntityState.Deleted)
                {
                    ColetarReferencias(entrada, referencias);
                }
            }

            // Filhos alterados/excluídos: o pai GRAVADO no banco também precisa ser da ótica
            foreach (var (tipoFilho, ids) in paiNoBanco)
            {
                var (fk, tipoPai) = TiposFilhos[tipoFilho];
                foreach (var (_, idPai) in LerArmazenado(tipoFilho, ids, fk))
                {
                    if (idPai.HasValue) Adicionar(posseNoBanco, tipoPai, idPai.Value);
                }
            }

            // OticaId gravado no banco dos registros alterados/excluídos (e dos pais)
            foreach (var (tipoDono, ids) in posseNoBanco)
            {
                var encontrados = LerArmazenado(tipoDono, ids, "OticaId");
                foreach (var (id, oticaGravada) in encontrados)
                {
                    ExigirPermitida(oticaGravada ?? Guid.Empty, tipoDono, "alterar");
                }

                // Pai que ainda não existe no banco precisa estar sendo inserido nesta mesma operação
                foreach (var id in ids.Where(i => !encontrados.ContainsKey(i)))
                {
                    if (!EstaSendoInserido(tipoDono, id))
                    {
                        Violacao($"{tipoDono.Name} {id} não encontrado.");
                    }
                }
            }

            // Referências (FKs) precisam estar visíveis pelos filtros globais
            foreach (var (tipoRef, ids) in referencias)
            {
                var visiveis = LerVisiveis(tipoRef, ids);
                var faltando = ids.Where(i => !visiveis.Contains(i)).ToList();
                if (faltando.Count > 0)
                {
                    Violacao($"referência a {tipoRef.Name} de outra ótica ({string.Join(", ", faltando.Take(3))}).");
                }
            }
        }

        // ------------------------------------------------------------------ regras

        private void ValidarOtica(EntityEntry entrada)
        {
            var id = (Guid)entrada.Property(nameof(Otica.Id)).CurrentValue!;
            if (entrada.State == EntityState.Added)
            {
                // Criar óticas é exclusivo do perfil Sistema e do cadastro público (ambos em modo sistema)
                Violacao("apenas o perfil Sistema pode criar óticas.");
            }
            ExigirPermitida(id, typeof(Otica), "alterar");
        }

        private void ResolverPaiAtual(Type tipoPai, Guid idPai, Type tipoFilho, Dictionary<Type, HashSet<Guid>> posseNoBanco)
        {
            var paiRastreado = _db.ChangeTracker.Entries()
                .FirstOrDefault(e => e.Metadata.ClrType == tipoPai && Equals(ObterIdOuNulo(e), idPai));

            if (paiRastreado != null && paiRastreado.State == EntityState.Added)
            {
                var oticaPai = (Guid)paiRastreado.Property("OticaId").CurrentValue!;
                ExigirPermitida(oticaPai, tipoFilho, "gravar");
                return;
            }

            // Pai existente: a posse é conferida no banco (valor gravado)
            Adicionar(posseNoBanco, tipoPai, idPai);
        }

        private void ColetarReferencias(EntityEntry entrada, Dictionary<Type, HashSet<Guid>> referencias)
        {
            var tipo = entrada.Metadata.ClrType;
            TiposFilhos.TryGetValue(tipo, out var filho);

            foreach (var fk in entrada.Metadata.GetForeignKeys())
            {
                var tipoPrincipal = fk.PrincipalEntityType.ClrType;
                if (!EhTipoIsolado(tipoPrincipal) || fk.Properties.Count != 1) continue;

                var nomeFk = fk.Properties[0].Name;
                if (nomeFk == "OticaId") continue;                       // posse, já validada
                if (filho.Fk != null && nomeFk == filho.Fk) continue;    // posse do filho, já validada

                var prop = entrada.Property(nomeFk);
                if (entrada.State == EntityState.Modified && !prop.IsModified) continue;
                if (prop.CurrentValue is not Guid id || id == Guid.Empty) continue;
                if (EstaSendoInserido(tipoPrincipal, id)) continue;      // validado como entidade própria

                var chavePrincipal = fk.PrincipalKey.Properties[0].Name;
                if (chavePrincipal != "Id" && chavePrincipal != "OsId") continue;
                Adicionar(referencias, tipoPrincipal, id);
            }
        }

        private static bool EhTipoIsolado(Type t) => t == typeof(Otica) || TiposDiretos.Contains(t) || TiposFilhos.ContainsKey(t);

        private void ExigirPermitida(Guid oticaId, Type tipo, string acao)
        {
            if (oticaId == Guid.Empty || !_tenant.OticasPermitidas.Contains(oticaId))
            {
                Violacao($"tentativa de {acao} {tipo.Name} da ótica {oticaId}.");
            }
        }

        private void Violacao(string detalhe)
        {
            var mensagem = $"Operação bloqueada pelo isolamento entre óticas: {detalhe}";
            Console.Error.WriteLine($"[ISOLAMENTO] usuario={_tenant.UsuarioId} perfil={_tenant.Perfil} otica={_tenant.OticaAtivaId} :: {mensagem}");
            throw new ViolacaoIsolamentoException(mensagem);
        }

        // ------------------------------------------------------------------ utilitários

        private bool EstaSendoInserido(Type tipo, Guid id) =>
            _db.ChangeTracker.Entries().Any(e => e.State == EntityState.Added && e.Metadata.ClrType == tipo && Equals(ObterIdOuNulo(e), id));

        private static Guid ObterId(EntityEntry e) => ObterIdOuNulo(e) ?? Guid.Empty;

        private static Guid? ObterIdOuNulo(EntityEntry e)
        {
            var pk = e.Metadata.FindPrimaryKey();
            if (pk == null || pk.Properties.Count != 1) return null;
            return e.Property(pk.Properties[0].Name).CurrentValue as Guid?;
        }

        private static void Adicionar(Dictionary<Type, HashSet<Guid>> mapa, Type tipo, Guid id)
        {
            if (id == Guid.Empty) return;
            if (!mapa.TryGetValue(tipo, out var set)) mapa[tipo] = set = new HashSet<Guid>();
            set.Add(id);
        }

        private string NomeChave(Type tipo) => _db.Model.FindEntityType(tipo)!.FindPrimaryKey()!.Properties[0].Name;

        /// <summary>Lê, IGNORANDO os filtros, o valor gravado de uma coluna Guid/Guid? para cada id.</summary>
        private Dictionary<Guid, Guid?> LerArmazenado(Type tipo, IEnumerable<Guid> ids, string propriedade)
        {
            var tipoProp = _db.Model.FindEntityType(tipo)!.FindProperty(propriedade)!.ClrType;
            var metodo = typeof(GuardiaoIsolamento)
                .GetMethod(nameof(LerArmazenadoGenerico), BindingFlags.NonPublic | BindingFlags.Instance)!
                .MakeGenericMethod(tipo, tipoProp);
            return (Dictionary<Guid, Guid?>)metodo.Invoke(this, new object[] { ids.ToList(), NomeChave(tipo), propriedade })!;
        }

        private Dictionary<Guid, Guid?> LerArmazenadoGenerico<T, TValor>(List<Guid> ids, string chave, string propriedade) where T : class
        {
            return _db.Set<T>()
                .IgnoreQueryFilters()
                .AsNoTracking()
                .Where(e => ids.Contains(EF.Property<Guid>(e, chave)))
                .Select(e => new { Id = EF.Property<Guid>(e, chave), Valor = EF.Property<TValor>(e, propriedade) })
                .AsEnumerable()
                .ToDictionary(x => x.Id, x => (Guid?)(object?)x.Valor);
        }

        /// <summary>Ids que o usuário enxerga COM os filtros globais aplicados.</summary>
        private HashSet<Guid> LerVisiveis(Type tipo, IEnumerable<Guid> ids)
        {
            var metodo = typeof(GuardiaoIsolamento)
                .GetMethod(nameof(LerVisiveisGenerico), BindingFlags.NonPublic | BindingFlags.Instance)!
                .MakeGenericMethod(tipo);
            return (HashSet<Guid>)metodo.Invoke(this, new object[] { ids.ToList(), NomeChave(tipo) })!;
        }

        private HashSet<Guid> LerVisiveisGenerico<T>(List<Guid> ids, string chave) where T : class
        {
            return _db.Set<T>()
                .AsNoTracking()
                .Where(e => ids.Contains(EF.Property<Guid>(e, chave)))
                .Select(e => EF.Property<Guid>(e, chave))
                .AsEnumerable()
                .ToHashSet();
        }
    }
}
