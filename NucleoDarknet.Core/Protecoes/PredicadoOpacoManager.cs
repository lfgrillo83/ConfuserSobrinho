using System;
using System.Collections.Generic;
using dnlib.DotNet.Emit;

namespace NucleoDarknet.Core.Protecoes
{
    /// <summary>
    /// Gerencia predicados opacos para ofuscação de fluxo de controle
    /// Predicados opacos são condições que sempre têm resultado previsível em tempo de compilação
    /// mas são opacas em tempo de análise estática
    /// </summary>
    public class PredicadoOpacoManager
    {
        /// <summary>
        /// Tipos de predicados opacos suportados
        /// </summary>
        public enum TipoPredicado
        {
            /// <summary>Sempre verdadeiro (resultado conhecido)</summary>
            AlwaysTrue = 0,

            /// <summary>Sempre falso</summary>
            AlwaysFalse = 1,

            /// <summary>Condição matemática opaca (ex: x == x)</summary>
            MathematicalIdentity = 2,

            /// <summary>Comparação de array que parece complexa</summary>
            ArrayComparison = 3,

            /// <summary>Conversão de tipo com resultado previsível</summary>
            TypeCasting = 4
        }

        /// <summary>
        /// Define um predicado opaco
        /// </summary>
        public class DefinicaoPredicado
        {
            public string Id { get; set; }
            public TipoPredicado Tipo { get; set; }
            public object? Valor1 { get; set; }
            public object? Valor2 { get; set; }
            public int ResultadoEsperado { get; set; } // 0 = false, 1 = true

            public DefinicaoPredicado(string id, TipoPredicado tipo, int resultado)
            {
                Id = id;
                Tipo = tipo;
                ResultadoEsperado = resultado;
            }
        }

        private readonly Dictionary<string, DefinicaoPredicado> _predicados =
            new Dictionary<string, DefinicaoPredicado>();
        private readonly Dictionary<string, DefinicaoPredicado> _predicadosCache =
            new Dictionary<string, DefinicaoPredicado>();
        private readonly EmissorPredicados _emissor = new EmissorPredicados();
        private int _contadorPredicados = 0;

        /// <summary>
        /// Cria ou obtém um predicado opaco cacheado "sempre verdadeiro"
        /// </summary>
        public string CriarPredicadoVerdadeiro()
        {
            const string CHAVE_CACHED = "cached_true";

            // Verificar se já foi criado na sessão
            if (_predicadosCache.TryGetValue(CHAVE_CACHED, out var cached))
            {
                return cached.Id;
            }

            // Criar novo
            var id = $"pred_true_{_contadorPredicados++}";
            var predicado = new DefinicaoPredicado(id, TipoPredicado.AlwaysTrue, 1)
            {
                Valor1 = 1,
                Valor2 = 1
            };
            _predicados[id] = predicado;
            _predicadosCache[CHAVE_CACHED] = predicado;
            return id;
        }

        /// <summary>
        /// Cria ou obtém um predicado opaco cacheado "sempre falso"
        /// </summary>
        public string CriarPredicadoFalso()
        {
            const string CHAVE_CACHED = "cached_false";

            // Verificar se já foi criado na sessão
            if (_predicadosCache.TryGetValue(CHAVE_CACHED, out var cached))
            {
                return cached.Id;
            }

            // Criar novo
            var id = $"pred_false_{_contadorPredicados++}";
            var predicado = new DefinicaoPredicado(id, TipoPredicado.AlwaysFalse, 0)
            {
                Valor1 = 1,
                Valor2 = 2
            };
            _predicados[id] = predicado;
            _predicadosCache[CHAVE_CACHED] = predicado;
            return id;
        }

        /// <summary>
        /// Cria um predicado com identidade matemática (x == x é sempre verdadeiro)
        /// </summary>
        public string CriarPredicadoIdentidade(int valor)
        {
            var id = $"pred_identity_{_contadorPredicados++}_{valor}";
            var predicado = new DefinicaoPredicado(id, TipoPredicado.MathematicalIdentity, 1)
            {
                Valor1 = valor,
                Valor2 = valor
            };
            _predicados[id] = predicado;
            return id;
        }

        /// <summary>
        /// Cria um predicado com comparação de array
        /// </summary>
        public string CriarPredicadoArrayComparacao(int[] array1, int[] array2)
        {
            var id = $"pred_array_{_contadorPredicados++}";
            var predicado = new DefinicaoPredicado(
                id,
                TipoPredicado.ArrayComparison,
                ArraysIguais(array1, array2) ? 1 : 0)
            {
                Valor1 = array1,
                Valor2 = array2
            };
            _predicados[id] = predicado;
            return id;
        }

        /// <summary>
        /// Cria um predicado baseado em conversão de tipo ((int)(long)x == x)
        /// </summary>
        public string CriarPredicadoConversaoTipo(int valor)
        {
            var id = $"pred_cast_{_contadorPredicados++}_{valor}";
            var predicado = new DefinicaoPredicado(id, TipoPredicado.TypeCasting, 1)
            {
                Valor1 = valor,
                Valor2 = valor
            };
            _predicados[id] = predicado;
            return id;
        }

        /// <summary>
        /// Emissor responsável por converter predicados registrados em IL real
        /// </summary>
        public EmissorPredicados ObterEmissor() => _emissor;

        /// <summary>
        /// Emite as instruções IL de um predicado previamente registrado.
        /// O IL resultante deixa um int32 (0 ou 1) no topo da pilha.
        /// </summary>
        /// <exception cref="ArgumentException">id não registrado</exception>
        public IList<Instruction> EmitirPredicado(string id)
        {
            var definicao = ObterPredicado(id);
            if (definicao == null)
                throw new ArgumentException($"Predicado não registrado: '{id}'", nameof(id));

            return _emissor.Emitir(definicao);
        }

        /// <summary>
        /// Obtém um predicado registrado
        /// </summary>
        public DefinicaoPredicado? ObterPredicado(string id)
        {
            _predicados.TryGetValue(id, out var predicado);
            return predicado;
        }

        /// <summary>
        /// Obtém o resultado esperado de um predicado
        /// </summary>
        public int ObterResultado(string id)
        {
            var predicado = ObterPredicado(id);
            return predicado?.ResultadoEsperado ?? 0;
        }

        /// <summary>
        /// Lista todos os predicados
        /// </summary>
        public IEnumerable<DefinicaoPredicado> ObterTodos() => _predicados.Values;

        /// <summary>
        /// Total de predicados criados
        /// </summary>
        public int ContarPredicados() => _predicados.Count;

        /// <summary>
        /// Limpa todos os predicados
        /// </summary>
        public void Limpar()
        {
            _predicados.Clear();
            _predicadosCache.Clear();
            _contadorPredicados = 0;
        }

        /// <summary>
        /// Obtém o tamanho do cache de predicados
        /// </summary>
        public int ObterTamanhoCachePredicados() => _predicadosCache.Count;

        private static bool ArraysIguais(int[] arr1, int[] arr2)
        {
            if (arr1.Length != arr2.Length)
                return false;

            for (int i = 0; i < arr1.Length; i++)
                if (arr1[i] != arr2[i])
                    return false;

            return true;
        }
    }
}
