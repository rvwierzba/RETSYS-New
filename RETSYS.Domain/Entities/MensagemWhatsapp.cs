using System;

namespace RETSYS.Domain.Entities
{
    /// <summary>
    /// Fila (outbox) de mensagens automáticas de WhatsApp de uma ótica.
    /// As mensagens são enfileiradas por eventos (OS criada, OS pronta) ou pela rotina diária
    /// (aniversário, recall, pós-venda, parcela vencendo) e enviadas pelo WhatsAppWorker.
    /// O texto é renderizado no momento do envio, com os dados atuais.
    /// </summary>
    public class MensagemWhatsapp
    {
        public Guid Id { get; set; } = Guid.NewGuid();

        public Guid OticaId { get; set; }
        public Otica? Otica { get; set; }

        /// <summary>Ver <see cref="TiposMensagemWhatsapp"/>.</summary>
        public string Tipo { get; set; } = TiposMensagemWhatsapp.OsCriada;

        public Guid? ClienteId { get; set; }
        public Cliente? Cliente { get; set; }

        public Guid? OrdemServicoId { get; set; }
        public OrdemServico? OrdemServico { get; set; }

        public Guid? ParcelaId { get; set; }

        /// <summary>Telefone normalizado (55DDDNUMERO) usado no envio.</summary>
        public string? Telefone { get; set; }

        /// <summary>Texto efetivamente enviado (preenchido no envio ou no teste manual).</summary>
        public string? Texto { get; set; }

        /// <summary>Ver <see cref="StatusMensagemWhatsapp"/>.</summary>
        public string Status { get; set; } = StatusMensagemWhatsapp.Pendente;

        public int Tentativas { get; set; }
        public string? UltimoErro { get; set; }

        /// <summary>Evita disparos duplicados (ex.: ANIVERSARIO:{clienteId}:{ano}).</summary>
        public string ChaveDeduplicacao { get; set; } = string.Empty;

        public DateTime CriadoEm { get; set; } = DateTime.UtcNow;
        public DateTime ProximaTentativaEm { get; set; } = DateTime.UtcNow;
        public DateTime? EnviadoEm { get; set; }
    }

    public static class TiposMensagemWhatsapp
    {
        public const string OsCriada = "OS_CRIADA";
        public const string OsPronta = "OS_PRONTA";
        public const string Aniversario = "ANIVERSARIO";
        public const string Recall = "RECALL";
        public const string PosVenda = "POS_VENDA";
        public const string ParcelaVencendo = "PARCELA_VENCENDO";
        public const string Teste = "TESTE";
    }

    public static class StatusMensagemWhatsapp
    {
        public const string Pendente = "PENDENTE";
        public const string Enviada = "ENVIADA";
        public const string Falha = "FALHA";
        public const string Cancelada = "CANCELADA";
    }

    public static class ProvedoresWhatsapp
    {
        /// <summary>Sem integração: apenas o botão manual (abre o WhatsApp Web com a mensagem pronta).</summary>
        public const string Manual = "MANUAL";
        /// <summary>Evolution API (self-hosted, pareamento por QR Code).</summary>
        public const string Evolution = "EVOLUTION";
        /// <summary>Z-API (SaaS brasileiro).</summary>
        public const string ZApi = "ZAPI";
        /// <summary>POST JSON genérico (n8n, Make, gateway próprio).</summary>
        public const string Webhook = "WEBHOOK";

        public static readonly string[] Todos = { Manual, Evolution, ZApi, Webhook };
    }
}
