using System;

namespace RETSYS.Domain.Entities
{
    /// <summary>
    /// Uma cobrança eletrônica gerada pelo RETSYS para um cliente da ótica (Pix na tela, link de pagamento,
    /// maquininha Point ou Pix pela chave da própria loja). Quando aprovada, o recebimento é lançado
    /// automaticamente na parcela, no saldo da OS ou na venda de balcão (ver <see cref="AlvosCobranca"/>).
    /// O dinheiro vai direto para a conta da ótica — o RETSYS só orquestra e registra.
    /// </summary>
    public class CobrancaPagamento
    {
        public Guid Id { get; set; } = Guid.NewGuid();

        public Guid OticaId { get; set; }
        public Otica? Otica { get; set; }

        /// <summary>O que a cobrança quita: PARCELA, SALDO_OS ou AVULSA (venda de balcão).</summary>
        public string Alvo { get; set; } = AlvosCobranca.Avulsa;

        public Guid? OrdemServicoId { get; set; }
        public OrdemServico? OrdemServico { get; set; }

        public Guid? ParcelaId { get; set; }
        public ParcelaPagamento? Parcela { get; set; }

        public Guid? VendaBalcaoId { get; set; }
        public VendaBalcao? VendaBalcao { get; set; }

        /// <summary>MERCADO_PAGO ou PIX_CHAVE (Pix pela chave da loja, sem intermediário).</summary>
        public string Provedor { get; set; } = ProvedoresPagamento.MercadoPago;

        /// <summary>PIX, LINK ou MAQUININHA.</summary>
        public string Meio { get; set; } = MeiosCobranca.Pix;

        public decimal Valor { get; set; }
        public string Descricao { get; set; } = string.Empty;

        /// <summary>PENDENTE, APROVADA, RECUSADA, CANCELADA, EXPIRADA, ESTORNADA.</summary>
        public string Status { get; set; } = StatusCobranca.Pendente;

        // ===== Identificadores no provedor =====
        /// <summary>Id do objeto criado no provedor (payment, preference ou order).</summary>
        public string? GatewayId { get; set; }
        /// <summary>Id do pagamento efetivo (payment id) quando aprovado.</summary>
        public string? GatewayPagamentoId { get; set; }
        public string? GatewayStatusDetalhe { get; set; }

        // ===== Dados para o cliente pagar =====
        public string? PixCopiaECola { get; set; }
        public string? QrCodeBase64 { get; set; }
        public string? LinkPagamento { get; set; }
        public string? TerminalId { get; set; }

        // ===== Dados do pagamento aprovado (conciliação e NFC-e) =====
        /// <summary>pix, credit_card, debit_card...</summary>
        public string? TipoPagamento { get; set; }
        public string? Bandeira { get; set; }
        public int? Parcelas { get; set; }
        public string? CodigoAutorizacao { get; set; }
        public string? Nsu { get; set; }
        public string? UltimosDigitos { get; set; }
        public decimal? ValorPago { get; set; }

        public DateTime CriadoEm { get; set; } = DateTime.UtcNow;
        public DateTime? ExpiraEm { get; set; }
        public DateTime? AprovadaEm { get; set; }
        public Guid? CriadoPorId { get; set; }

        /// <summary>O recebimento já foi lançado na parcela/OS/venda (garante idempotência do webhook).</summary>
        public bool BaixaAplicada { get; set; }
        public string? UltimoErro { get; set; }

        public bool Finalizada => Status != StatusCobranca.Pendente;
    }

    public static class AlvosCobranca
    {
        public const string Parcela = "PARCELA";
        public const string SaldoOs = "SALDO_OS";
        public const string Avulsa = "AVULSA";
    }

    public static class MeiosCobranca
    {
        public const string Pix = "PIX";
        public const string Link = "LINK";
        public const string Maquininha = "MAQUININHA";
    }

    public static class StatusCobranca
    {
        public const string Pendente = "PENDENTE";
        public const string Aprovada = "APROVADA";
        public const string Recusada = "RECUSADA";
        public const string Cancelada = "CANCELADA";
        public const string Expirada = "EXPIRADA";
        public const string Estornada = "ESTORNADA";
    }

    public static class ProvedoresPagamento
    {
        /// <summary>Sem integração: a ótica usa a maquininha que já tem e registra o pagamento manualmente.</summary>
        public const string Nenhum = "NENHUM";
        public const string MercadoPago = "MERCADO_PAGO";
        /// <summary>Pix pela chave da própria loja (BR Code estático): gratuito, baixa manual.</summary>
        public const string PixChave = "PIX_CHAVE";
    }
}
