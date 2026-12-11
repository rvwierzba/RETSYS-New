using System;
using System.Globalization;
using System.Linq;
using System.Text;

namespace RETSYS.Infrastructure.Pagamentos
{
    /// <summary>
    /// Gera o "Pix copia e cola" (BR Code / EMV-MPM) a partir da chave Pix da própria ótica, conforme o
    /// Manual de Padrões para Iniciação do Pix (Banco Central). É gratuito e não passa por intermediário:
    /// o cliente paga direto na conta da loja. Como não há webhook, a baixa no sistema é manual.
    /// </summary>
    public static class PixBrCode
    {
        public static string Gerar(string chave, string nomeRecebedor, string cidade, decimal valor, string? identificador = null, string? descricao = null)
        {
            if (string.IsNullOrWhiteSpace(chave)) throw new ArgumentException("Chave Pix não informada.", nameof(chave));
            if (valor <= 0) throw new ArgumentException("Valor deve ser maior que zero.", nameof(valor));

            var chaveNormalizada = NormalizarChave(chave);
            var conta = Campo("00", "br.gov.bcb.pix") + Campo("01", chaveNormalizada);
            var desc = Limpar(descricao ?? string.Empty, 40);
            // A descrição só cabe se o campo 26 não passar de 99 caracteres
            if (!string.IsNullOrEmpty(desc) && conta.Length + 4 + desc.Length <= 99) conta += Campo("02", desc);

            var txid = new string((identificador ?? string.Empty).Where(char.IsLetterOrDigit).Take(25).ToArray());
            if (string.IsNullOrEmpty(txid)) txid = "***";

            var sb = new StringBuilder();
            sb.Append(Campo("00", "01"));                    // Payload Format Indicator
            sb.Append(Campo("26", conta));                   // Merchant Account Information (Pix)
            sb.Append(Campo("52", "0000"));                  // Merchant Category Code
            sb.Append(Campo("53", "986"));                   // Moeda: BRL
            sb.Append(Campo("54", valor.ToString("0.00", CultureInfo.InvariantCulture)));
            sb.Append(Campo("58", "BR"));
            sb.Append(Campo("59", Limpar(nomeRecebedor, 25, "RECEBEDOR")));
            sb.Append(Campo("60", Limpar(cidade, 15, "BRASIL")));
            sb.Append(Campo("62", Campo("05", txid)));       // Additional Data: txid
            sb.Append("6304");
            sb.Append(Crc16(sb.ToString()));
            return sb.ToString();
        }

        /// <summary>CPF/CNPJ só dígitos, e-mail minúsculo, telefone com +55, chave aleatória como está.</summary>
        public static string NormalizarChave(string chave)
        {
            var c = chave.Trim();
            if (c.Contains('@')) return c.ToLowerInvariant();
            if (c.StartsWith("+")) return "+" + new string(c.Where(char.IsDigit).ToArray());
            var digitos = new string(c.Where(char.IsDigit).ToArray());
            // CPF (11) ou CNPJ (14) digitados com pontuação
            if ((digitos.Length == 11 || digitos.Length == 14) && c.All(ch => char.IsDigit(ch) || ".-/ ".Contains(ch))) return digitos;
            return c; // chave aleatória (EVP)
        }

        private static string Campo(string id, string valor) => id + valor.Length.ToString("00") + valor;

        /// <summary>Remove acentos e caracteres fora do padrão, em maiúsculas, limitado ao tamanho do campo.</summary>
        private static string Limpar(string texto, int max, string padrao = "")
        {
            var semAcento = new string(texto.Normalize(NormalizationForm.FormD)
                .Where(ch => CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark).ToArray());
            var limpo = new string(semAcento.Where(ch => ch < 128 && (char.IsLetterOrDigit(ch) || " .-".Contains(ch))).ToArray()).Trim().ToUpperInvariant();
            if (limpo.Length > max) limpo = limpo[..max].Trim();
            return string.IsNullOrEmpty(limpo) ? padrao : limpo;
        }

        /// <summary>CRC16-CCITT (polinômio 0x1021, inicial 0xFFFF), em hexadecimal maiúsculo.</summary>
        public static string Crc16(string dados)
        {
            ushort crc = 0xFFFF;
            foreach (var b in Encoding.UTF8.GetBytes(dados))
            {
                crc ^= (ushort)(b << 8);
                for (int i = 0; i < 8; i++)
                    crc = (crc & 0x8000) != 0 ? (ushort)((crc << 1) ^ 0x1021) : (ushort)(crc << 1);
            }
            return crc.ToString("X4");
        }
    }
}
