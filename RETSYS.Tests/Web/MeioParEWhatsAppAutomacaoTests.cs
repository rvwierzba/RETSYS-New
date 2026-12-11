using RETSYS.Domain.Entities;
using RETSYS.Web.Services.WhatsApp;
using Xunit;

namespace RETSYS.Tests.Web
{
    public class MeioParEWhatsAppAutomacaoTests
    {
        [Theory]
        [InlineData(400, null, 50, 200)]     // usa o padrão da loja
        [InlineData(400, 60, 50, 240)]       // % da própria linha tem prioridade
        [InlineData(333.33, null, 55, 183.33)]
        [InlineData(400, null, 0, 200)]      // padrão inválido cai para 50%
        public void PrecoMeioPar_RespeitaPercentualDaLinhaOuPadrao(decimal par, int? percLinha, decimal percPadrao, decimal esperado)
        {
            var preco = new LentePreco { PrecoVenda = par, PercentualMeioPar = percLinha };
            Assert.Equal(esperado, preco.CalcularPrecoMeioPar(percPadrao));
        }

        [Theory]
        [InlineData("(11) 98765-4321", "5511987654321")]
        [InlineData("11 3333-4444", "551133334444")]
        [InlineData("+55 (21) 99999-0000", "5521999990000")]
        [InlineData("011987654321", "5511987654321")]
        [InlineData("12345", "")]
        [InlineData("119718811297", "")]          // 12 dígitos sem DDI: digitação errada
        [InlineData("(11) 8765-43210", "")]       // 11 dígitos de celular sem o 9 inicial
        [InlineData(null, "")]
        public void Telefone_EhNormalizadoParaPadraoInternacional(string? entrada, string esperado)
        {
            Assert.Equal(esperado, TelefoneWhatsApp.Normalizar(entrada));
        }

        [Fact]
        public void Template_PersonalizadoTemPrioridadeSobreOPadrao()
        {
            var cfg = new ConfiguracaoLoja { WhatsappMsgAniversarioTemplate = "Parabéns {cliente} da {otica}!" };
            var texto = ServicoMensagensWhatsApp.Aplicar(
                ServicoMensagensWhatsApp.TemplateDoTipo(cfg, TiposMensagemWhatsapp.Aniversario),
                ServicoMensagensWhatsApp.Base("Maria Souza", "Ótica Retina"));
            Assert.Equal("Parabéns Maria da Ótica Retina!", texto);

            Assert.Equal(ServicoMensagensWhatsApp.TemplateRecallPadrao,
                ServicoMensagensWhatsApp.TemplateDoTipo(new ConfiguracaoLoja(), TiposMensagemWhatsapp.Recall));
        }

        [Fact]
        public void ResumoDaOs_IndicaMeioPar()
        {
            var os = new OrdemServico
            {
                NumeroOS = "123",
                Cliente = new Cliente { Nome = "João Silva" },
                LenteDescricaoManual = "Monofocal 1.56",
                Financeiro = new OsFinanceiro { MeioPar = true, ValorRestante = 50m }
            };
            var v = ServicoMensagensWhatsApp.VariaveisDaOs(os, new ConfiguracaoLoja { NomeLoja = "Ótica X" });
            Assert.Contains("(meio par)", v["resumo_pedido"]);
            Assert.Equal("João", v["cliente"]);
            Assert.Contains("50,00", v["saldo_devedor"]);
        }

        [Theory]
        [InlineData(ProvedoresWhatsapp.Evolution, "https://evo.minhaotica.com.br", "loja1", "chave", 0)]
        [InlineData(ProvedoresWhatsapp.Evolution, "", "loja1", "chave", 1)]
        [InlineData(ProvedoresWhatsapp.ZApi, null, "inst", "tok", 0)]
        [InlineData(ProvedoresWhatsapp.ZApi, null, null, null, 2)]
        [InlineData(ProvedoresWhatsapp.Webhook, "nao-e-url", null, null, 1)]
        [InlineData(ProvedoresWhatsapp.Manual, null, null, null, 0)]
        public void Configuracao_DoProvedor_EhValidada(string provedor, string? url, string? instancia, string? token, int pendencias)
        {
            var cfg = new ConfiguracaoLoja { WhatsappProvedor = provedor, WhatsappApiUrl = url, WhatsappInstancia = instancia, WhatsappApiToken = token };
            Assert.Equal(pendencias, ServicoEnvioWhatsApp.ValidarConfiguracao(cfg).Count);
        }
    }
}
