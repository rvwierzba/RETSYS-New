using Microsoft.EntityFrameworkCore;
using RETSYS.Domain.Entities;
using RETSYS.Infrastructure.Data;

namespace RETSYS.Web.Services.WhatsApp
{
    /// <summary>Normaliza telefones para o formato exigido pelos provedores (55 + DDD + número).</summary>
    public static class TelefoneWhatsApp
    {
        public static string Normalizar(string? telefone)
        {
            if (string.IsNullOrWhiteSpace(telefone)) return string.Empty;
            var digitos = new string(telefone.Where(char.IsDigit).ToArray());
            if (digitos.StartsWith("0")) digitos = digitos.TrimStart('0');
            if (digitos.Length == 10 || digitos.Length == 11) digitos = "55" + digitos;
            // Brasil: 55 + DDD (2, sem zero) + 8 dígitos (fixo) ou 9 dígitos começando com 9 (celular)
            if (!digitos.StartsWith("55") || digitos.Length is not (12 or 13) || digitos[2] == '0') return string.Empty;
            if (digitos.Length == 13 && digitos[4] != '9') return string.Empty;
            return digitos;
        }

        public static string LinkManual(string telefoneNormalizado, string mensagem) =>
            string.IsNullOrEmpty(telefoneNormalizado)
                ? string.Empty
                : $"https://api.whatsapp.com/send?phone={telefoneNormalizado}&text={Uri.EscapeDataString(mensagem)}";
    }

    /// <summary>
    /// Templates padrão e montagem do texto das mensagens (usado pelo envio automático e pelos botões manuais).
    /// Variáveis disponíveis: {cliente} {cliente_completo} {otica} {numero_os} {resumo_pedido} {previsao_entrega}
    /// {status_pagamento} {saldo_devedor} {data_exame} {medico} {numero_parcela} {valor_parcela} {vencimento}.
    /// </summary>
    public class ServicoMensagensWhatsApp
    {
        public const string TemplateCadastroPadrao = @"Olá {cliente}! 👋 A sua Ordem de Serviço *#{numero_os}* na *{otica}* foi registrada com sucesso!

📋 *Resumo do Pedido:*
{resumo_pedido}

📅 *Previsão de Entrega:* {previsao_entrega}

Seus óculos serão montados com toda a atenção e passarão por uma rigorosa conferência de qualidade. ✨
Assim que estiverem prontos para retirada, te avisaremos por aqui no WhatsApp.

Agradecemos imensamente pela preferência e confiança! 👓";

        public const string TemplateProntoPadrao = @"Olá {cliente}! ✨ Ótimas notícias: Seus óculos da Ordem de Serviço *#{numero_os}* estão *PRONTOS* para retirada na *{otica}*! 👓🎉

💳 *Situação do Pagamento:* {status_pagamento}
{saldo_devedor}

Você já pode passar em nossa loja para retirar seus óculos e realizar o ajuste facial. Aguardamos sua visita! 😊";

        public const string TemplateAniversarioPadrao = @"Feliz aniversário, {cliente}! 🎉🎂
Toda a equipe da *{otica}* deseja um novo ciclo cheio de saúde e alegria.
Como presente, você tem uma condição especial na sua próxima compra este mês. Passe aqui para conferir! 👓";

        public const string TemplateRecallPadrao = @"Olá, {cliente}! Tudo bem? 👋
Já faz cerca de 1 ano desde o seu último exame de vista ({data_exame}). Cuidar da saúde visual é muito importante!
Que tal agendar uma nova avaliação? A *{otica}* está à disposição para ajudar. 👓";

        public const string TemplatePosVendaPadrao = @"Olá, {cliente}! Aqui é da *{otica}*. 😊
Como está a adaptação com seus novos óculos (OS #{numero_os})?
Se precisar de qualquer ajuste nas plaquetas ou hastes, é só passar na loja — é gratuito!";

        public const string TemplateParcelaPadrao = @"Olá, {cliente}! Aqui é da *{otica}*. 😊
Lembrete amigável: a parcela {numero_parcela} do seu carnê (OS #{numero_os}), no valor de *R$ {valor_parcela}*, vence em *{vencimento}*.
Se já pagou, desconsidere esta mensagem. Obrigado!";

        private readonly ApplicationDbContext _db;

        public ServicoMensagensWhatsApp(ApplicationDbContext db) => _db = db;

        public static string TemplateDoTipo(ConfiguracaoLoja? cfg, string tipo) => tipo switch
        {
            TiposMensagemWhatsapp.OsCriada => Escolher(cfg?.WhatsappMsgCadastroTemplate, TemplateCadastroPadrao),
            TiposMensagemWhatsapp.OsPronta => Escolher(cfg?.WhatsappMsgProntoTemplate, TemplateProntoPadrao),
            TiposMensagemWhatsapp.Aniversario => Escolher(cfg?.WhatsappMsgAniversarioTemplate, TemplateAniversarioPadrao),
            TiposMensagemWhatsapp.Recall => Escolher(cfg?.WhatsappMsgRecallTemplate, TemplateRecallPadrao),
            TiposMensagemWhatsapp.PosVenda => Escolher(cfg?.WhatsappMsgPosVendaTemplate, TemplatePosVendaPadrao),
            TiposMensagemWhatsapp.ParcelaVencendo => Escolher(cfg?.WhatsappMsgParcelaTemplate, TemplateParcelaPadrao),
            _ => string.Empty
        };

        private static string Escolher(string? personalizado, string padrao) =>
            string.IsNullOrWhiteSpace(personalizado) ? padrao : personalizado;

        public static string Aplicar(string template, IReadOnlyDictionary<string, string> variaveis)
        {
            var texto = template;
            foreach (var (chave, valor) in variaveis)
            {
                texto = texto.Replace("{" + chave + "}", valor ?? string.Empty);
            }
            return texto.Trim();
        }

        /// <summary>Variáveis de uma OS (Cliente, Financeiro e Otica precisam estar carregados).</summary>
        public static Dictionary<string, string> VariaveisDaOs(OrdemServico os, ConfiguracaoLoja? cfg)
        {
            var nomeCliente = os.Cliente?.Nome ?? "Cliente";
            var armacao = !string.IsNullOrWhiteSpace(os.Financeiro?.Armacao?.ModeloReferencia)
                ? os.Financeiro!.Armacao!.ModeloReferencia
                : (!string.IsNullOrWhiteSpace(os.ArmacaoModeloManual) ? os.ArmacaoModeloManual! : "Armação Própria / Balcão");
            var lente = !string.IsNullOrWhiteSpace(os.Financeiro?.LentePreco?.Lente?.Tipo)
                ? os.Financeiro!.LentePreco!.Lente.Tipo
                : (!string.IsNullOrWhiteSpace(os.LenteDescricaoManual) ? os.LenteDescricaoManual! : "Lentes Graduadas");
            if (os.Financeiro?.MeioPar == true) lente += " (meio par)";

            var restante = os.Financeiro?.ValorRestante ?? 0m;
            var variaveis = Base(nomeCliente, NomeOtica(cfg, os.Otica));
            variaveis["numero_os"] = os.NumeroOS;
            variaveis["resumo_pedido"] = $"👓 *Armação:* {armacao}\n🔬 *Lentes:* {lente}";
            variaveis["previsao_entrega"] = os.DataPrevistaEntrega != default ? os.DataPrevistaEntrega.ToString("dd/MM/yyyy") : "A combinar";
            variaveis["status_pagamento"] = restante <= 0 ? "Totalmente Quitado ✅" : $"Pendente (Saldo de R$ {restante:N2}) ⏳";
            variaveis["saldo_devedor"] = restante > 0
                ? $"*Valor a acertar na retirada:* R$ {restante:N2}"
                : "Nenhum valor pendente. Seu pedido já está 100% quitado!";
            return variaveis;
        }

        public static Dictionary<string, string> Base(string nomeCompleto, string nomeOtica) => new()
        {
            ["cliente"] = (nomeCompleto ?? "Cliente").Trim().Split(' ')[0],
            ["cliente_completo"] = nomeCompleto ?? "Cliente",
            ["otica"] = nomeOtica
        };

        public static string NomeOtica(ConfiguracaoLoja? cfg, Otica? otica) =>
            !string.IsNullOrWhiteSpace(cfg?.NomeLoja) ? cfg!.NomeLoja : (otica?.Nome ?? "Ótica");

        /// <summary>
        /// Monta telefone e texto de uma mensagem da fila com os dados ATUAIS do banco.
        /// Retorna null quando o registro de origem não existe mais.
        /// </summary>
        public async Task<(string Telefone, string Texto)?> RenderizarAsync(MensagemWhatsapp msg, ConfiguracaoLoja cfg, CancellationToken ct = default)
        {
            var template = TemplateDoTipo(cfg, msg.Tipo);

            if (msg.Tipo is TiposMensagemWhatsapp.OsCriada or TiposMensagemWhatsapp.OsPronta or TiposMensagemWhatsapp.PosVenda)
            {
                var os = await CarregarOsAsync(msg.OrdemServicoId, msg.OticaId, ct);
                if (os == null) return null;
                return (TelefoneWhatsApp.Normalizar(os.Cliente?.Telefone), Aplicar(template, VariaveisDaOs(os, cfg)));
            }

            if (msg.Tipo == TiposMensagemWhatsapp.ParcelaVencendo)
            {
                var parcela = await _db.ParcelasPagamento
                    .Include(p => p.OrdemServico).ThenInclude(o => o.Cliente)
                    .Include(p => p.OrdemServico).ThenInclude(o => o.Otica)
                    .FirstOrDefaultAsync(p => p.Id == msg.ParcelaId && p.OrdemServico.OticaId == msg.OticaId, ct);
                if (parcela == null) return null;
                var v = Base(parcela.OrdemServico.Cliente?.Nome ?? "Cliente", NomeOtica(cfg, parcela.OrdemServico.Otica));
                v["numero_os"] = parcela.OrdemServico.NumeroOS;
                v["numero_parcela"] = parcela.NumeroParcela.ToString("00");
                v["valor_parcela"] = parcela.Valor.ToString("N2");
                v["vencimento"] = parcela.DataVencimento.ToString("dd/MM/yyyy");
                return (TelefoneWhatsApp.Normalizar(parcela.OrdemServico.Cliente?.Telefone), Aplicar(template, v));
            }

            if (msg.Tipo is TiposMensagemWhatsapp.Aniversario or TiposMensagemWhatsapp.Recall)
            {
                var cliente = await _db.Clientes
                    .Include(c => c.Otica)
                    .Include(c => c.Receitas)
                    .FirstOrDefaultAsync(c => c.Id == msg.ClienteId && c.OticaId == msg.OticaId, ct);
                if (cliente == null) return null;
                var v = Base(cliente.Nome, NomeOtica(cfg, cliente.Otica));
                var ultima = cliente.Receitas.OrderByDescending(r => r.DataExame).FirstOrDefault();
                var dataExame = ultima?.DataExame ?? cliente.DataReceita ?? cliente.DataUltimaCompra;
                v["data_exame"] = dataExame?.ToString("dd/MM/yyyy") ?? "último exame";
                v["medico"] = ultima?.MedicoNome ?? "seu oftalmologista";
                return (TelefoneWhatsApp.Normalizar(cliente.Telefone), Aplicar(template, v));
            }

            if (msg.Tipo == TiposMensagemWhatsapp.Teste)
            {
                return (msg.Telefone ?? string.Empty, msg.Texto ?? string.Empty);
            }

            return null;
        }

        public Task<OrdemServico?> CarregarOsAsync(Guid? osId, Guid oticaId, CancellationToken ct = default) =>
            _db.OrdensServico
                .Include(os => os.Cliente)
                .Include(os => os.Otica)
                .Include(os => os.Financeiro).ThenInclude(f => f!.LentePreco).ThenInclude(lp => lp!.Lente)
                .Include(os => os.Financeiro).ThenInclude(f => f!.Armacao)
                .FirstOrDefaultAsync(os => os.Id == osId && os.OticaId == oticaId, ct);
    }
}
