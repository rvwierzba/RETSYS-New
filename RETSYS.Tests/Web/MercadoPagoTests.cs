using System.Security.Cryptography;
using System.Text;
using RETSYS.Web.Services.Pagamentos;
using Xunit;

namespace RETSYS.Tests.Web
{
    public class MercadoPagoTests
    {
        private static string Assinar(string manifest, string segredo) =>
            Convert.ToHexString(HMACSHA256.HashData(Encoding.UTF8.GetBytes(segredo), Encoding.UTF8.GetBytes(manifest))).ToLowerInvariant();

        [Fact]
        public void AssinaturaDoWebhook_ValidaManifestOficial()
        {
            const string segredo = "segredo-do-painel";
            var v1 = Assinar("id:123456;request-id:abc-1;ts:1704908010;", segredo);

            Assert.True(ClienteMercadoPago.AssinaturaValida($"ts=1704908010,v1={v1}", "abc-1", "123456", segredo));
            Assert.False(ClienteMercadoPago.AssinaturaValida($"ts=1704908010,v1={v1}", "abc-1", "999999", segredo)); // outro pagamento
            Assert.False(ClienteMercadoPago.AssinaturaValida($"ts=1704908010,v1={v1}", "abc-1", "123456", "outro-segredo"));
            Assert.False(ClienteMercadoPago.AssinaturaValida(null, "abc-1", "123456", segredo));
            Assert.False(ClienteMercadoPago.AssinaturaValida("lixo", "abc-1", "123456", segredo));
        }

        [Fact]
        public void AssinaturaDoWebhook_AceitaIdAlfanumericoEmMinusculo()
        {
            const string segredo = "s";
            var v1 = Assinar("id:ord01abc;ts:10;", segredo);
            Assert.True(ClienteMercadoPago.AssinaturaValida($"ts=10,v1={v1}", null, "ORD01ABC", segredo));
        }

        [Fact]
        public void ReferenciaExterna_IdaEVolta()
        {
            var id = Guid.NewGuid();
            Assert.Equal(id, ServicoCobrancas.IdDaReferencia(ServicoCobrancas.Referencia(id)));
            Assert.Null(ServicoCobrancas.IdDaReferencia("PEDIDO-123"));
            Assert.Null(ServicoCobrancas.IdDaReferencia(null));
        }

        [Fact]
        public void UrlDeAutorizacao_UsaPkceEStateSemExporSegredo()
        {
            var mp = new ClienteMercadoPago(null!, new OpcoesMercadoPago
            {
                ClientId = "123", ClientSecret = "SEGREDO", RedirectUri = "https://wo-retsys.tech/configuracoes/mercadopago/retorno"
            });
            var url = mp.UrlAutorizacao("estado1", ClienteMercadoPago.NovoCodeVerifier());

            Assert.StartsWith("https://auth.mercadopago.com.br/authorization?client_id=123&response_type=code", url);
            Assert.Contains("state=estado1", url);
            Assert.Contains("code_challenge_method=S256", url);
            Assert.Contains(Uri.EscapeDataString("https://wo-retsys.tech/configuracoes/mercadopago/retorno"), url);
            Assert.DoesNotContain("SEGREDO", url);
        }

        private static System.Text.Json.Nodes.JsonNode Order(string status, string detalhe, string? e2e = null) =>
            System.Text.Json.Nodes.JsonNode.Parse(
                "{ \"id\":\"ORD01\", \"status\":\"" + status + "\", \"status_detail\":\"" + detalhe + "\", \"external_reference\":\"RETSYS-abc\"," +
                " \"total_paid_amount\":\"50.00\", \"last_updated_date\":\"2026-12-11T18:00:00.000Z\"," +
                " \"transactions\":{\"payments\":[{\"id\":\"PAY01\",\"amount\":\"50.00\",\"paid_amount\":\"50.00\",\"status\":\"" + status + "\"," +
                " \"payment_method\":{\"id\":\"pix\",\"type\":\"bank_transfer\"" + (e2e != null ? ",\"e2e_id\":\"" + e2e + "\"" : "") + "}}]} }")!;

        [Theory]
        [InlineData("action_required", "waiting_transfer", "PENDENTE")]
        [InlineData("processing", "in_process", "PENDENTE")]
        [InlineData("processed", "accredited", "APROVADA")]
        [InlineData("canceled", "expired", "EXPIRADA")]
        [InlineData("failed", "expired", "EXPIRADA")]
        [InlineData("canceled", "canceled_transaction", "CANCELADA")]
        [InlineData("failed", "rejected_by_issuer", "RECUSADA")]
        [InlineData("refunded", "refunded", "ESTORNADA")]
        public void OrderDoPix_StatusMapeado(string status, string detalhe, string esperado) =>
            Assert.Equal(esperado, ClienteMercadoPago.MapearOrder(Order(status, detalhe)).StatusRetsys);

        [Fact]
        public void OrderDoPixPaga_GuardaE2eEValor()
        {
            var s = ClienteMercadoPago.MapearOrder(Order("processed", "accredited", "E1234567820261211180000"));
            Assert.Equal("E1234567820261211180000", s.Nsu);
            Assert.Equal(50m, s.ValorPago);
            Assert.Equal("bank_transfer", s.TipoPagamento);
            Assert.Equal("RETSYS-abc", s.ExternalReference);
            Assert.Equal(new DateTime(2026, 12, 11, 18, 0, 0, DateTimeKind.Utc), s.AprovadoEm);
        }

        [Fact]
        public void QrCode_EhPngValido()
        {
            var png = Convert.FromBase64String(ServicoCobrancas.QrPng("00020126...6304ABCD"));
            Assert.Equal(new byte[] { 0x89, 0x50, 0x4E, 0x47 }, png[..4]);
        }
    }
}
