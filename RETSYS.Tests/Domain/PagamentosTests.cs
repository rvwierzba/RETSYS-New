using System.Collections.Generic;
using RETSYS.Domain.Entities;
using RETSYS.Domain.Enums;
using RETSYS.Infrastructure.Pagamentos;
using Xunit;

namespace RETSYS.Tests.Domain
{
    public class PagamentosTests
    {
        // Exemplo oficial do Manual de Padrões para Iniciação do Pix (Banco Central)
        private const string ExemploBacen =
            "00020126580014br.gov.bcb.pix0136123e4567-e12b-12d1-a456-4266554400005204000053039865802BR5913Fulano de Tal6008BRASILIA62070503***6304";

        [Fact]
        public void Crc16_ConfereComOExemploDoBancoCentral()
        {
            Assert.Equal("1D3D", PixBrCode.Crc16(ExemploBacen));
        }

        private static Dictionary<string, string> LerTlv(string s)
        {
            var campos = new Dictionary<string, string>();
            int i = 0;
            while (i < s.Length)
            {
                var id = s.Substring(i, 2); var tam = int.Parse(s.Substring(i + 2, 2));
                campos[id] = s.Substring(i + 4, tam); i += 4 + tam;
            }
            return campos;
        }

        [Fact]
        public void BrCode_TemCamposObrigatoriosECrcValido()
        {
            var codigo = PixBrCode.Gerar("12.345.678/0001-95", "Ótica São João Ltda", "São Paulo", 1250.5m, "OS-1040/P2");
            var campos = LerTlv(codigo);

            Assert.Equal("01", campos["00"]);
            Assert.Equal("986", campos["53"]);
            Assert.Equal("1250.50", campos["54"]);
            Assert.Equal("BR", campos["58"]);
            Assert.Equal("OTICA SAO JOAO LTDA", campos["59"]);
            Assert.Equal("SAO PAULO", campos["60"]);
            var conta = LerTlv(campos["26"]);
            Assert.Equal("br.gov.bcb.pix", conta["00"]);
            Assert.Equal("12345678000195", conta["01"]);          // CNPJ sem pontuação
            Assert.Equal("OS1040P2", LerTlv(campos["62"])["05"]);  // txid só alfanumérico
            Assert.Equal(PixBrCode.Crc16(codigo[..^4]), codigo[^4..]);
        }

        [Theory]
        [InlineData("Loja@Exemplo.com.br", "loja@exemplo.com.br")]
        [InlineData("+55 (11) 98888-7777", "+5511988887777")]
        [InlineData("123.456.789-09", "12345678909")]
        [InlineData("123e4567-e12b-12d1-a456-426655440000", "123e4567-e12b-12d1-a456-426655440000")]
        public void ChavePix_EhNormalizada(string entrada, string esperado) =>
            Assert.Equal(esperado, PixBrCode.NormalizarChave(entrada));

        private static OrdemServico NovaOsComParcelas(decimal restante, params decimal[] parcelas)
        {
            var os = new OrdemServico { Financeiro = new OsFinanceiro { ValorRestante = restante } };
            int n = 1;
            foreach (var v in parcelas) os.Parcelas.Add(new ParcelaPagamento { NumeroParcela = n++, Valor = v });
            return os;
        }

        [Fact]
        public void QuitarParcela_AbateSaldoEQuitaOsNaUltima()
        {
            var os = NovaOsComParcelas(300m, 150m, 150m);
            var p = new List<ParcelaPagamento>(os.Parcelas);

            Assert.True(RegistroRecebimento.QuitarParcela(p[0], os, 0m, MetodoPagamento.PIX, "Pix"));
            Assert.Equal(150m, os.Financeiro.ValorRestante);
            Assert.Null(os.Financeiro.DataQuitacao);
            Assert.Equal(150m, p[0].ValorPago);

            Assert.False(RegistroRecebimento.QuitarParcela(p[0], os, 0m, null, null)); // idempotente
            Assert.True(RegistroRecebimento.QuitarParcela(p[1], os, 160m, null, null, juros: 10m));
            Assert.Equal(0m, os.Financeiro.ValorRestante);
            Assert.NotNull(os.Financeiro.DataQuitacao);
        }

        [Fact]
        public void QuitarSaldo_EEstorno_RestauramOEstado()
        {
            var os = NovaOsComParcelas(300m, 150m, 150m);
            var valor = RegistroRecebimento.QuitarSaldoOs(os, "CARTAO_CREDITO", 3, "Link", null);

            Assert.Equal(300m, valor);
            Assert.Equal(0m, os.Financeiro.ValorRestante);
            Assert.Equal(3, os.Financeiro.ParcelasRetirada);
            Assert.All(os.Parcelas, p => Assert.True(p.Paga));

            RegistroRecebimento.EstornarSaldoOs(os, valor, "Estorno");
            Assert.Equal(300m, os.Financeiro.ValorRestante);
            Assert.Null(os.Financeiro.DataQuitacao);
            Assert.All(os.Parcelas, p => Assert.False(p.Paga));
        }

        [Theory]
        [InlineData("credit_card", "CARTAO_CREDITO")]
        [InlineData("debit_card", "CARTAO_DEBITO")]
        [InlineData("bank_transfer", "PIX")]
        [InlineData(null, "PIX")]
        public void TipoDoProvedor_ViraFormaDoRetsys(string? tipo, string forma) =>
            Assert.Equal(forma, RegistroRecebimento.FormaDoTipo(tipo).Forma);
    }
}
