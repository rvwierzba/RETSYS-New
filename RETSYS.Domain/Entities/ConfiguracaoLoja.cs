using System;

namespace RETSYS.Domain.Entities
{
    /// <summary>
    /// Parâmetros de uma ótica (1 registro por ótica). Editado pelo gestor em /configuracoes.
    /// </summary>
    public class ConfiguracaoLoja
    {
        public Guid Id { get; set; } = Guid.NewGuid();

        public Guid OticaId { get; set; }
        public Otica? Otica { get; set; }

        public string NomeLoja { get; set; } = "Ótica Matriz";
        public string Cnpj { get; set; } = string.Empty;

        // ===== PIX (OpenPix) =====
        public string? PixApiKey { get; set; }
        public bool PixAtivo => !string.IsNullOrWhiteSpace(PixApiKey);

        // ===== Tabela de preços =====
        /// <summary>
        /// Percentual padrão do valor de tabela cobrado quando o cliente leva MEIO PAR (apenas uma lente).
        /// Pode ser sobrescrito por linha da tabela em <see cref="LentePreco.PercentualMeioPar"/>.
        /// </summary>
        public decimal PercentualMeioPar { get; set; } = 50.00m;

        // ===== WhatsApp: número e mensagens =====
        public string? WhatsappNumero { get; set; }
        public string? WhatsappMsgCadastroTemplate { get; set; }
        public string? WhatsappMsgProntoTemplate { get; set; }
        public string? WhatsappMsgAniversarioTemplate { get; set; }
        public string? WhatsappMsgRecallTemplate { get; set; }
        public string? WhatsappMsgPosVendaTemplate { get; set; }
        public string? WhatsappMsgParcelaTemplate { get; set; }

        // ===== WhatsApp: integração para envio automático =====
        /// <summary>MANUAL, EVOLUTION, ZAPI ou WEBHOOK (ver ProvedoresWhatsapp).</summary>
        public string WhatsappProvedor { get; set; } = ProvedoresWhatsapp.Manual;
        /// <summary>URL base da API (Evolution/Webhook). Para Z-API, opcional (padrão https://api.z-api.io).</summary>
        public string? WhatsappApiUrl { get; set; }
        /// <summary>Token/API key do provedor. Nunca é devolvido inteiro para o navegador.</summary>
        public string? WhatsappApiToken { get; set; }
        /// <summary>Nome da instância (Evolution) ou ID da instância (Z-API).</summary>
        public string? WhatsappInstancia { get; set; }
        /// <summary>Client-Token de segurança da conta (somente Z-API).</summary>
        public string? WhatsappClientToken { get; set; }

        // ===== WhatsApp: gatilhos automáticos =====
        public bool WhatsappAutoOsCriada { get; set; }
        public bool WhatsappAutoOsPronta { get; set; }
        public bool WhatsappAutoAniversario { get; set; }
        public bool WhatsappAutoRecall { get; set; }
        public bool WhatsappAutoPosVenda { get; set; }
        public bool WhatsappAutoParcelaVencendo { get; set; }

        /// <summary>Hora local (America/Sao_Paulo) em que a rotina diária dispara (aniversário, recall...).</summary>
        public int WhatsappHoraRotinaDiaria { get; set; } = 9;
        /// <summary>Quantos dias antes do vencimento avisar a parcela do carnê.</summary>
        public int WhatsappDiasAntesVencimento { get; set; } = 2;
        /// <summary>Última data (local) em que a rotina diária rodou para esta ótica.</summary>
        public DateTime? WhatsappUltimaRotinaDiaria { get; set; }

        public bool WhatsappAutomacaoAtiva =>
            !string.IsNullOrWhiteSpace(WhatsappProvedor) && WhatsappProvedor != ProvedoresWhatsapp.Manual;
    }
}
