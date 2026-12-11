using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace RETSYS.Domain.Entities
{
    [Table("lentes_tabela_precos")]
    public class LentePreco
    {
        [Key]
        public Guid Id { get; set; } = Guid.NewGuid();

        [Required]
        [Column("lente_id")]
        public Guid LenteId { get; set; }

        [ForeignKey("LenteId")]
        public virtual Lente Lente { get; set; } = null!;

        [Required]
        [Column("tipo")]
        public string Tipo { get; set; } = "MONOFOCAL"; // MONOFOCAL, BIFOCAL, PROGRESSIVA, OCUPACIONAL

        [Required]
        [Column("indice_refracao", TypeName = "decimal(4,2)")]
        public decimal IndiceRefracao { get; set; } // Ex: 1.56, 1.67, 1.74

        [Column("tratamento")]
        [MaxLength(100)]
        public string? Tratamento { get; set; } 

        [Required]
        [Column("preco_custo", TypeName = "decimal(10,2)")]
        public decimal PrecoCusto { get; set; } // Visível apenas para ADMIN

        [Required]
        [Column("preco_venda", TypeName = "decimal(10,2)")]
        public decimal PrecoVenda { get; set; }

        /// <summary>
        /// Percentual do PrecoVenda cobrado no MEIO PAR (uma lente). Nulo = usa o padrão da ótica
        /// (ConfiguracaoLoja.PercentualMeioPar).
        /// </summary>
        [Column("percentual_meio_par", TypeName = "decimal(5,2)")]
        public decimal? PercentualMeioPar { get; set; }

        /// <summary>Percentual efetivo do meio par: o da linha ou, se vazio, o padrão da ótica.</summary>
        public decimal PercentualMeioParEfetivo(decimal percentualPadraoOtica) =>
            PercentualMeioPar is > 0 ? PercentualMeioPar.Value : (percentualPadraoOtica > 0 ? percentualPadraoOtica : 50m);

        /// <summary>Preço de venda de UMA lente (meio par), arredondado em centavos.</summary>
        public decimal CalcularPrecoMeioPar(decimal percentualPadraoOtica) =>
            CalcularMeioPar(PrecoVenda, PercentualMeioParEfetivo(percentualPadraoOtica));

        public static decimal CalcularMeioPar(decimal precoPar, decimal percentual) =>
            Math.Round(precoPar * Math.Clamp(percentual, 0m, 100m) / 100m, 2, MidpointRounding.AwayFromZero);

        [Required]
        [Column("ativo")]
        public bool Ativo { get; set; } = true;
    }
}