using Microsoft.EntityFrameworkCore;
using RETSYS.Domain.Entities;
using RETSYS.Domain.Enums;
using RETSYS.Infrastructure.Data;
using RETSYS.Infrastructure.Tenancy;
using Xunit;

namespace RETSYS.Tests.Domain
{
    /// <summary>
    /// Garante as camadas de isolamento que NÃO dependem dos controllers:
    /// filtros globais do EF (leitura) e GuardiaoIsolamento (gravação).
    /// </summary>
    public class IsolamentoGlobalTests
    {
        private readonly string _banco = Guid.NewGuid().ToString();
        private readonly Guid _matriz = Guid.NewGuid();
        private readonly Guid _filial = Guid.NewGuid();
        private readonly Guid _outraRede = Guid.NewGuid();
        private Guid _clienteMatriz, _clienteOutraRede, _vendedorMatriz, _vendedorOutraRede, _osMatriz, _osOutraRede, _lenteMatriz;

        public IsolamentoGlobalTests()
        {
            using var db = Contexto(t => t.AtivarModoSistema());
            db.Oticas.AddRange(
                new Otica { Id = _matriz, Nome = "Rede A - Matriz" },
                new Otica { Id = _filial, Nome = "Rede A - Filial", MatrizId = _matriz },
                new Otica { Id = _outraRede, Nome = "Rede B" });

            var vm = new Usuario { OticaId = _matriz, Nome = "Vend A", Email = "a@a", SenhaHash = "x", Perfil = PerfilUsuario.Vendedor };
            var vb = new Usuario { OticaId = _outraRede, Nome = "Vend B", Email = "b@b", SenhaHash = "x", Perfil = PerfilUsuario.Vendedor };
            var cm = new Cliente { OticaId = _matriz, Nome = "Cliente A" };
            var cb = new Cliente { OticaId = _outraRede, Nome = "Cliente B" };
            db.AddRange(vm, vb, cm, cb);

            var om = NovaOs(_matriz, cm.Id, vm.Id, "1");
            var ob = NovaOs(_outraRede, cb.Id, vb.Id, "1");
            db.OrdensServico.AddRange(om, ob);

            var lente = new Lente { OticaId = _matriz, CodigoSku = "L1", Laboratorio = "Essilor", Tipo = "Mono" };
            lente.Precos.Add(new LentePreco { Tipo = "MONOFOCAL", IndiceRefracao = 1.56m, PrecoVenda = 400m });
            db.Lentes.Add(lente);
            db.SaveChanges();

            (_clienteMatriz, _clienteOutraRede, _vendedorMatriz, _vendedorOutraRede, _osMatriz, _osOutraRede, _lenteMatriz)
                = (cm.Id, cb.Id, vm.Id, vb.Id, om.Id, ob.Id, lente.Id);
        }

        private static OrdemServico NovaOs(Guid otica, Guid cliente, Guid vendedor, string numero)
        {
            var os = new OrdemServico { OticaId = otica, ClienteId = cliente, VendedorId = vendedor, NumeroOS = numero, Status = "EM_ABERTO", DataPrevistaEntrega = DateTime.UtcNow };
            os.Receita = new OsReceita { OsId = os.Id };
            os.Financeiro = new OsFinanceiro { OsId = os.Id, ValorLente = 100m, ValorTotalLiquido = 100m };
            return os;
        }

        private ApplicationDbContext Contexto(Action<ContextoTenant> configurar)
        {
            var tenant = new ContextoTenant();
            configurar(tenant);
            var opcoes = new DbContextOptionsBuilder<ApplicationDbContext>().UseInMemoryDatabase(_banco).Options;
            return new ApplicationDbContext(opcoes, tenant);
        }

        private ApplicationDbContext ComoLoja(Guid otica, Guid? matriz = null, params Guid[] extras) =>
            Contexto(t => t.Definir(Guid.NewGuid(), "Admin", otica, new[] { otica }.Concat(extras), matriz, ignorarFiltros: false));

        [Fact]
        public void Leitura_SemWhere_SoDevolveDadosDaPropriaOtica()
        {
            using var db = ComoLoja(_outraRede);

            Assert.All(db.OrdensServico.ToList(), os => Assert.Equal(_outraRede, os.OticaId));
            Assert.Single(db.Clientes.ToList());
            Assert.Single(db.Usuarios.ToList());
            // Entidades filhas herdam o filtro do pai
            Assert.Single(db.OsFinanceiros.ToList());
            // Catálogo da Rede A não aparece para a Rede B
            Assert.Empty(db.LentesTabelaPrecos.ToList());
            Assert.Null(db.OrdensServico.FirstOrDefault(o => o.Id == _osMatriz));
        }

        [Fact]
        public void Leitura_SemUsuarioResolvido_NaoEnxergaNada()
        {
            using var db = Contexto(_ => { });
            Assert.Empty(db.OrdensServico.ToList());
            Assert.Empty(db.Usuarios.ToList());
        }

        [Fact]
        public void Filial_LeTabelaDeLentesDaMatriz_MasNaoGravaNela()
        {
            using var db = ComoLoja(_filial, matriz: _matriz);
            Assert.Single(db.LentesTabelaPrecos.ToList());
            Assert.Empty(db.OrdensServico.ToList()); // OSs da matriz continuam invisíveis

            db.LentesTabelaPrecos.Add(new LentePreco { LenteId = _lenteMatriz, Tipo = "MONOFOCAL", IndiceRefracao = 1.67m, PrecoVenda = 1m });
            Assert.Throws<ViolacaoIsolamentoException>(() => db.SaveChanges());
        }

        [Fact]
        public void Gravacao_ComOticaDeOutraLoja_EhBloqueada()
        {
            using var db = ComoLoja(_matriz);
            db.Clientes.Add(new Cliente { OticaId = _outraRede, Nome = "Intruso" });
            Assert.Throws<ViolacaoIsolamentoException>(() => db.SaveChanges());
        }

        [Fact]
        public void Alteracao_DeRegistroDeOutraOtica_EhBloqueadaMesmoTrocandoOticaId()
        {
            using var db = ComoLoja(_matriz);
            var alheio = db.Clientes.IgnoreQueryFilters().First(c => c.Id == _clienteOutraRede);
            alheio.OticaId = _matriz; // tentativa de "sequestrar" o cliente
            alheio.Nome = "Roubado";
            Assert.Throws<ViolacaoIsolamentoException>(() => db.SaveChanges());
        }

        [Fact]
        public void Referencia_ACadastroDeOutraOtica_EhBloqueada()
        {
            using var db = ComoLoja(_matriz);
            db.OrdensServico.Add(NovaOs(_matriz, _clienteOutraRede, _vendedorMatriz, "99"));
            Assert.Throws<ViolacaoIsolamentoException>(() => db.SaveChanges());
        }

        [Fact]
        public void FilhoDeRegistroDeOutraOtica_EhBloqueado()
        {
            using var db = ComoLoja(_matriz);
            db.ParcelasPagamento.Add(new ParcelaPagamento { OrdemServicoId = _osOutraRede, NumeroParcela = 1, DescricaoParcela = "x", Valor = 1m });
            Assert.Throws<ViolacaoIsolamentoException>(() => db.SaveChanges());
        }

        [Fact]
        public void OperacaoLegitima_DaPropriaLoja_Passa()
        {
            using var db = ComoLoja(_matriz);
            db.OrdensServico.Add(NovaOs(_matriz, _clienteMatriz, _vendedorMatriz, "2"));
            var cliente = db.Clientes.First();
            cliente.Telefone = "11999999999";
            db.SaveChanges();

            Assert.Equal(2, db.OrdensServico.Count());
        }

        [Fact]
        public void Dono_EnxergaERedeInteira_MasNaoOutraRede()
        {
            using var db = Contexto(t => t.Definir(Guid.NewGuid(), "Dono", _matriz, new[] { _matriz, _filial }, null, false));
            db.Clientes.Add(new Cliente { OticaId = _filial, Nome = "Cliente da filial" });
            db.SaveChanges();

            Assert.Equal(2, db.Clientes.Count());
            Assert.DoesNotContain(db.Clientes.ToList(), c => c.OticaId == _outraRede);
        }

        [Fact]
        public void Elevar_LiberaSomenteDentroDoBloco()
        {
            using var db = ComoLoja(_matriz);
            using (db.Tenant!.Elevar())
            {
                Assert.Equal(2, db.Usuarios.Count());
            }
            Assert.Equal(1, db.Usuarios.Count());
        }

        [Fact]
        public void CobrancaPagamento_IsoladaPorOtica()
        {
            using (var sys = Contexto(t => t.AtivarModoSistema()))
            {
                sys.CobrancasPagamento.Add(new CobrancaPagamento { OticaId = _outraRede, Alvo = AlvosCobranca.SaldoOs, OrdemServicoId = _osOutraRede, Valor = 10m, Descricao = "B" });
                sys.SaveChanges();
            }

            using var db = ComoLoja(_matriz);
            Assert.Empty(db.CobrancasPagamento.ToList());

            // Não pode cobrar OS de outra ótica, nem gravar cobrança com OticaId alheio
            db.CobrancasPagamento.Add(new CobrancaPagamento { OticaId = _matriz, Alvo = AlvosCobranca.SaldoOs, OrdemServicoId = _osOutraRede, Valor = 10m, Descricao = "x" });
            Assert.Throws<ViolacaoIsolamentoException>(() => db.SaveChanges());
            db.ChangeTracker.Clear();
            db.CobrancasPagamento.Add(new CobrancaPagamento { OticaId = _outraRede, Alvo = AlvosCobranca.Avulsa, Valor = 10m, Descricao = "x" });
            Assert.Throws<ViolacaoIsolamentoException>(() => db.SaveChanges());
            db.ChangeTracker.Clear();

            db.CobrancasPagamento.Add(new CobrancaPagamento { OticaId = _matriz, Alvo = AlvosCobranca.SaldoOs, OrdemServicoId = _osMatriz, Valor = 10m, Descricao = "ok" });
            db.SaveChanges();
            Assert.Single(db.CobrancasPagamento.ToList());
        }

        [Fact]
        public void OsMarcadaComoPronta_EnfileiraWhatsAppQuandoGatilhoLigado()
        {
            using (var sys = Contexto(t => t.AtivarModoSistema()))
            {
                sys.ConfiguracoesLoja.Add(new ConfiguracaoLoja
                {
                    OticaId = _matriz, NomeLoja = "A", WhatsappProvedor = ProvedoresWhatsapp.Webhook,
                    WhatsappApiUrl = "https://exemplo.test/hook", WhatsappAutoOsPronta = true
                });
                sys.SaveChanges();
            }

            using var db = ComoLoja(_matriz);
            var os = db.OrdensServico.First(o => o.Id == _osMatriz);
            os.Status = "PRONTA";
            db.SaveChanges();
            os.Status = "ENTREGUE";
            db.SaveChanges();
            os.Status = "PRONTA"; // voltar a PRONTA não duplica o aviso
            db.SaveChanges();

            var msgs = db.MensagensWhatsapp.Where(m => m.OrdemServicoId == _osMatriz).ToList();
            Assert.Single(msgs);
            Assert.Equal(TiposMensagemWhatsapp.OsPronta, msgs[0].Tipo);
            Assert.Equal(StatusMensagemWhatsapp.Pendente, msgs[0].Status);
        }
    }
}
