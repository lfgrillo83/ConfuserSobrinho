using System;
using System.Text;

namespace NucleoDarknet.Core.Protecoes
{
    /// <summary>
    /// Gera nomes aleatórios e ofuscados para símbolos
    /// Suporta múltiplos estilos: ASCII, Unicode, CJK
    /// </summary>
    public class GeradorNomesAleatorios
    {
        private readonly Random _random;
        private readonly NomeEstilo _estilo;

        /// <summary>
        /// Estilos de geração de nomes
        /// </summary>
        public enum NomeEstilo
        {
            /// <summary>Letras ASCII padrão (a-z, A-Z)</summary>
            ASCII = 0,

            /// <summary>Letras com acentos (ü, ö, ñ, etc)</summary>
            Unicode = 1,

            /// <summary>Caracteres CJK (Chinês/Japonês/Coreano) - confuso para engenharia reversa</summary>
            CJK = 2,

            /// <summary>Mistura: ASCII + Unicode + símbolos visuais similares (lI|, 0O, etc)</summary>
            Confusionista = 3
        }

        public GeradorNomesAleatorios(NomeEstilo estilo = NomeEstilo.ASCII, int semente = 0)
        {
            _estilo = estilo;
            _random = semente == 0 ? new Random() : new Random(semente);
        }

        /// <summary>
        /// Gera um nome aleatório único
        /// </summary>
        public string Gerar(int comprimento = 8)
        {
            if (comprimento < 1)
                throw new ArgumentOutOfRangeException(nameof(comprimento), "Comprimento deve ser >= 1");

            return _estilo switch
            {
                NomeEstilo.ASCII => GerarASCII(comprimento),
                NomeEstilo.Unicode => GerarUnicode(comprimento),
                NomeEstilo.CJK => GerarCJK(comprimento),
                NomeEstilo.Confusionista => GerarConfusionista(comprimento),
                _ => GerarASCII(comprimento)
            };
        }

        private string GerarASCII(int comprimento)
        {
            var sb = new StringBuilder(comprimento);
            for (int i = 0; i < comprimento; i++)
            {
                // Alternar maiúsculas/minúsculas para mais ofuscação
                char c = (char)(_random.Next(2) == 0
                    ? _random.Next('a', 'z' + 1)
                    : _random.Next('A', 'Z' + 1));
                sb.Append(c);
            }
            return sb.ToString();
        }

        private string GerarUnicode(int comprimento)
        {
            var sb = new StringBuilder(comprimento);
            // Intervalo de caracteres latinos estendidos
            int[] faixas = { 0x00C0, 0x0100, 0x0180, 0x0250, 0x1E00 };

            for (int i = 0; i < comprimento; i++)
            {
                int faixa = faixas[_random.Next(faixas.Length)];
                int offset = _random.Next(32);
                char c = (char)(faixa + offset);
                sb.Append(c);
            }
            return sb.ToString();
        }

        private string GerarCJK(int comprimento)
        {
            var sb = new StringBuilder(comprimento);
            // Ideogramas CJK Unificados (U+4E00 a U+9FFF)
            for (int i = 0; i < comprimento; i++)
            {
                int codePoint = _random.Next(0x4E00, 0xA000);
                sb.Append((char)codePoint);
            }
            return sb.ToString();
        }

        private string GerarConfusionista(int comprimento)
        {
            // Mistura caracteres visuais similares: I (maiúscula i), l (L minúscula), | (pipe), etc
            var caracteres = new[] { 'I', 'l', 'O', '0', '1', 'i', 'o' };
            var sb = new StringBuilder(comprimento);

            for (int i = 0; i < comprimento; i++)
            {
                sb.Append(caracteres[_random.Next(caracteres.Length)]);
            }
            return sb.ToString();
        }

        /// <summary>
        /// Cria uma chave reversível para o nome (XOR com semente)
        /// </summary>
        public static int GerarChaveReversivelPara(string nome)
        {
            int chave = 0;
            foreach (char c in nome)
            {
                chave = chave * 31 + c;
            }
            return Math.Abs(chave);
        }
    }
}
