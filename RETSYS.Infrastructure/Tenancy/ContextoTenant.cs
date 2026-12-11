using System;
using System.Collections.Generic;
using System.Linq;

namespace RETSYS.Infrastructure.Tenancy
{
    /// <summary>
    /// Contexto de isolamento multi-ótica da requisição (escopo: 1 por request / 1 por escopo de DI).
    ///
    /// É preenchido UMA vez por requisição pelo middleware <c>ResolvedorTenantMiddleware</c> (RETSYS.Web)
    /// e consumido pelo <c>ApplicationDbContext</c> para:
    ///  1. aplicar filtros globais (HasQueryFilter) em TODAS as consultas das entidades da ótica;
    ///  2. validar no SaveChanges que nada é gravado/alterado/excluído fora das óticas permitidas.
    ///
    /// Estado padrão = BLOQUEADO (nenhuma ótica permitida). Assim, qualquer código que rode sem um usuário
    /// autenticado (login, cadastro, jobs em segundo plano) não enxerga nada até declarar explicitamente
    /// o que precisa: <see cref="AtivarModoSistema"/> (rotinas internas) ou IgnoreQueryFilters() pontual.
    /// </summary>
    public sealed class ContextoTenant
    {
        private static readonly Guid[] Vazio = Array.Empty<Guid>();

        /// <summary>Quando verdadeiro os filtros globais e a trava de gravação são ignorados.</summary>
        public bool IgnorarFiltros { get; private set; }

        /// <summary>Indica se o contexto já foi resolvido para um usuário (ou para modo sistema).</summary>
        public bool Resolvido { get; private set; }

        public Guid? UsuarioId { get; private set; }
        public string Perfil { get; private set; } = string.Empty;

        /// <summary>Ótica em que o usuário está operando agora (loja ativa).</summary>
        public Guid OticaAtivaId { get; private set; } = Guid.Empty;

        /// <summary>
        /// Óticas em que o usuário pode LER e GRAVAR dados operacionais (clientes, OS, vendas, estoque...).
        /// Admin/Vendedor: só a própria loja. Dono: matriz + filiais da rede. Sistema: ignora filtros.
        /// </summary>
        public Guid[] OticasPermitidas { get; private set; } = Vazio;

        /// <summary>
        /// Óticas cujo CATÁLOGO compartilhado pode ser lido (tabela de lentes da matriz é herdada pelas filiais).
        /// = OticasPermitidas + matriz da loja ativa. Só vale para leitura de Lentes/LentePreco/Otica.
        /// </summary>
        public Guid[] OticasCatalogo { get; private set; } = Vazio;

        /// <summary>Define o contexto de um usuário autenticado.</summary>
        public void Definir(Guid usuarioId, string perfil, Guid oticaAtivaId, IEnumerable<Guid> oticasPermitidas, Guid? matrizId, bool ignorarFiltros)
        {
            UsuarioId = usuarioId;
            Perfil = perfil ?? string.Empty;
            OticaAtivaId = oticaAtivaId;
            IgnorarFiltros = ignorarFiltros;

            var permitidas = oticasPermitidas.Where(id => id != Guid.Empty).Distinct().ToList();
            OticasPermitidas = permitidas.ToArray();

            var catalogo = new List<Guid>(permitidas);
            if (matrizId.HasValue && matrizId.Value != Guid.Empty && !catalogo.Contains(matrizId.Value))
            {
                catalogo.Add(matrizId.Value);
            }
            OticasCatalogo = catalogo.ToArray();
            Resolvido = true;
        }

        /// <summary>
        /// Libera acesso irrestrito. Use SOMENTE em rotinas internas sem usuário (migrations, seeder,
        /// worker do WhatsApp, login/cadastro) e sempre filtrando por OticaId explicitamente no código.
        /// </summary>
        public void AtivarModoSistema()
        {
            IgnorarFiltros = true;
            Resolvido = true;
        }

        /// <summary>Volta ao estado bloqueado (nenhuma ótica visível).</summary>
        public void Bloquear()
        {
            IgnorarFiltros = false;
            UsuarioId = null;
            Perfil = string.Empty;
            OticaAtivaId = Guid.Empty;
            OticasPermitidas = Vazio;
            OticasCatalogo = Vazio;
            Resolvido = false;
        }

        /// <summary>
        /// Executa um trecho com os filtros desligados e restaura o estado anterior em seguida
        /// (ex.: verificar unicidade global de e-mail).
        /// </summary>
        public IDisposable Elevar()
        {
            var anterior = IgnorarFiltros;
            IgnorarFiltros = true;
            return new Restaurador(() => IgnorarFiltros = anterior);
        }

        public bool PodeGravarNa(Guid oticaId) => IgnorarFiltros || OticasPermitidas.Contains(oticaId);

        private sealed class Restaurador : IDisposable
        {
            private Action? _acao;
            public Restaurador(Action acao) => _acao = acao;
            public void Dispose() { _acao?.Invoke(); _acao = null; }
        }
    }

    /// <summary>Tentativa de gravar ou referenciar dados de uma ótica que o usuário não pode acessar.</summary>
    public sealed class ViolacaoIsolamentoException : InvalidOperationException
    {
        public ViolacaoIsolamentoException(string mensagem) : base(mensagem) { }
    }
}
