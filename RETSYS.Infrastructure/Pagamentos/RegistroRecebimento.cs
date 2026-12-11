using System;
using System.Linq;
using RETSYS.Domain.Entities;
using RETSYS.Domain.Enums;

namespace RETSYS.Infrastructure.Pagamentos
{
    /// <summary>
    /// Regra ÚNICA de lançamento de recebimentos de OS (usada pelo carnê, pelo caixa e pelas cobranças
    /// automáticas do Mercado Pago / Pix). Mantém parcela, saldo da OS e quitação consistentes entre si.
    /// Não grava no banco: quem chama faz o SaveChanges.
    /// </summary>
    public static class RegistroRecebimento
    {
        /// <summary>
        /// Baixa uma parcela e abate o valor principal dela do saldo da OS.
        /// Juros/multa ficam registrados na parcela e não abatem saldo (são acréscimos).
        /// </summary>
        public static bool QuitarParcela(ParcelaPagamento parcela, OrdemServico? os, decimal valorPago,
            MetodoPagamento? metodo, string? observacao, decimal juros = 0m, decimal multa = 0m)
        {
            if (parcela.DataPagamento.HasValue) return false;

            parcela.DataPagamento = DateTime.UtcNow;
            parcela.ValorPago = valorPago > 0 ? valorPago : parcela.Valor;
            parcela.JurosAtraso = juros;
            parcela.MultaAtraso = multa;
            parcela.Metodo = metodo ?? parcela.Metodo;
            if (!string.IsNullOrWhiteSpace(observacao)) parcela.ObservacaoPagamento = observacao.Length > 250 ? observacao[..250] : observacao;

            var fin = os?.Financeiro;
            if (fin != null && fin.ValorRestante > 0)
            {
                fin.ValorRestante = Math.Max(0m, fin.ValorRestante - parcela.Valor);
                if (fin.ValorRestante == 0m) fin.DataQuitacao ??= DateTime.UtcNow;
            }
            return true;
        }

        /// <summary>
        /// Quita todo o saldo da OS de uma vez (ex.: cliente paga o restante antes ou na retirada).
        /// As parcelas em aberto passam a constar como pagas. Não marca a OS como entregue.
        /// </summary>
        public static decimal QuitarSaldoOs(OrdemServico os, string formaPagamento, int? parcelasCartao, string observacao, Guid? registradoPorId)
        {
            var fin = os.Financeiro;
            if (fin == null || fin.ValorRestante <= 0) return 0m;

            var valor = fin.ValorRestante;
            fin.ValorRecebidoRetirada = (fin.ValorRecebidoRetirada ?? 0m) + valor;
            fin.FormaPagamentoRetirada = formaPagamento;
            fin.ParcelasRetirada = formaPagamento == "CARTAO_CREDITO" ? parcelasCartao : null;
            fin.ValorRestante = 0m;
            fin.DataQuitacao = DateTime.UtcNow;
            fin.QuitacaoRegistradaPorId = registradoPorId;

            foreach (var p in os.Parcelas.Where(p => !p.DataPagamento.HasValue))
            {
                p.DataPagamento = DateTime.UtcNow;
                p.ValorPago ??= p.Valor;
                p.ObservacaoPagamento ??= observacao;
            }
            return valor;
        }

        /// <summary>Desfaz a baixa de uma parcela (estorno): volta a ficar em aberto e o saldo é restaurado.</summary>
        public static void EstornarParcela(ParcelaPagamento parcela, OrdemServico? os, string observacao)
        {
            if (!parcela.DataPagamento.HasValue) return;
            parcela.DataPagamento = null;
            parcela.ValorPago = null;
            parcela.ObservacaoPagamento = observacao;
            if (os?.Financeiro != null)
            {
                os.Financeiro.ValorRestante += parcela.Valor;
                os.Financeiro.DataQuitacao = null;
            }
        }

        /// <summary>Desfaz a quitação do saldo feita por uma cobrança estornada.</summary>
        public static void EstornarSaldoOs(OrdemServico os, decimal valor, string observacao)
        {
            var fin = os.Financeiro;
            if (fin == null) return;
            fin.ValorRestante += valor;
            fin.ValorRecebidoRetirada = Math.Max(0m, (fin.ValorRecebidoRetirada ?? 0m) - valor);
            fin.DataQuitacao = null;
            var restante = valor;
            foreach (var p in os.Parcelas.Where(p => p.DataPagamento.HasValue).OrderByDescending(p => p.NumeroParcela))
            {
                if (restante <= 0) break;
                p.DataPagamento = null;
                p.ValorPago = null;
                p.ObservacaoPagamento = observacao;
                restante -= p.Valor;
            }
        }

        /// <summary>Converte o tipo de pagamento do provedor (pix, credit_card...) na forma usada pelo RETSYS.</summary>
        public static (string Forma, MetodoPagamento Metodo) FormaDoTipo(string? tipoPagamento) => (tipoPagamento ?? "").ToLowerInvariant() switch
        {
            "credit_card" or "credito" or "credit" => ("CARTAO_CREDITO", MetodoPagamento.CARTAO_CREDITO),
            "debit_card" or "debito" or "debit" or "prepaid_card" => ("CARTAO_DEBITO", MetodoPagamento.CARTAO_DEBITO),
            "ticket" or "boleto" => ("BOLETO", MetodoPagamento.BOLETO),
            _ => ("PIX", MetodoPagamento.PIX),
        };
    }
}
