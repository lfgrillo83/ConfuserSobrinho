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
        private readonly object _lock = new object();

        /// <summary>
        /// Cria ou obtém um predicado opaco cacheado "sempre verdadeiro"
        /// Thread-safe via lock
        /// </summary>
        public string CriarPredicadoVerdadeiro()
        {
            lock (_lock)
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
        }

        /// <summary>
        /// Cria ou obtém um predicado opaco cacheado "sempre falso"
        /// Thread-safe via lock
        /// </summary>
        public string CriarPredicadoFalso()
        {
            lock (_lock)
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
        }

        /// <summary>
        /// Cria um predicado com identidade matemática (x == x é sempre verdadeiro)
        /// Thread-safe via lock
        /// </summary>
        public string CriarPredicadoIdentidade(int valor)
        {
            lock (_lock)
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
        }

        /// <summary>
        /// Cria um predicado com comparação de array
        /// Thread-safe via lock
        /// </summary>
        public string CriarPredicadoArrayComparacao(int[] array1, int[] array2)
        {
            lock (_lock)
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
        }

        /// <summary>
        /// Cria um predicado baseado em conversão de tipo ((int)(long)x == x)
        /// Thread-safe via lock
        /// </summary>
        public string CriarPredicadoConversaoTipo(int valor)
        {
            lock (_lock)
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
        /// Thread-safe via lock
        /// </summary>
        public void Limpar()
        {
            lock (_lock)
            {
                _predicados.Clear();
                _predicadosCache.Clear();
                _contadorPredicados = 0;
            }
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

    /// <summary>
    /// Valida se uma sequência de instruções mantém stack state consistente
    /// Importante para exception handling: se houver throw, stack deve estar correto
    /// </summary>
    public class StackStateValidator
    {
        /// <summary>
        /// Simula execução das instruções e retorna delta de stack
        /// Detecta underflows e inconsistências
        /// Implementação pragmática baseada em opcodes comuns
        /// </summary>
        public static int CalcularStackDelta(IList<Instruction> instructions)
        {
            int stackDelta = 0;

            foreach (var inst in instructions)
            {
                // Instrução throw requer 1 valor na pilha (a exceção)
                if (inst.OpCode == OpCodes.Throw)
                {
                    if (stackDelta < 1)
                        throw new InvalidOperationException(
                            "Throw sem exceção no stack: stack delta insuficiente");
                    return 0; // throw limpa stack e transfere controle
                }

                // Instrução ret também requer consistência
                if (inst.OpCode == OpCodes.Ret)
                {
                    // ret pode deixar 0 ou 1 valor dependendo do tipo de retorno
                    // Permitir ambos para simplicidade
                    return stackDelta;
                }

                // Calcular delta do opcode usando categorias simples
                int delta = CalcularStackDeltaOpcodeSimples(inst.OpCode);

                stackDelta += delta;

                // Detectar underflow apenas para operações que sabemos
                if (delta < 0 && stackDelta < 0)
                    throw new InvalidOperationException(
                        $"Stack underflow em {inst.OpCode.Name}: delta={stackDelta}");
            }

            return stackDelta;
        }

        /// <summary>
        /// Calcula delta de stack para um opcode específico
        /// Usa heurística simples: operações comuns de push/pop
        /// </summary>
        private static int CalcularStackDeltaOpcodeSimples(OpCode op)
        {
            // Categorizar por nome do opcode
            var nome = op.Name.ToLowerInvariant();

            // Push operations
            if (nome.StartsWith("ldc.") || nome.StartsWith("ldf.") ||
                nome.StartsWith("ldb.") || nome == "ldnull" ||
                nome.StartsWith("ldarg") || nome.StartsWith("ldloc") ||
                nome.StartsWith("ldelem") || nome == "dup")
            {
                return 1;
            }

            // Pop operations (sem push)
            if (nome == "pop" || nome.StartsWith("stloc") ||
                nome.StartsWith("starg") || nome.StartsWith("stelem") ||
                nome.StartsWith("stfld") || nome.StartsWith("stsfld"))
            {
                return -1;
            }

            // Binary operations (pop 2, push 1)
            if (nome == "add" || nome == "sub" || nome == "mul" ||
                nome == "div" || nome == "rem" || nome == "ceq" ||
                nome == "and" || nome == "or" || nome == "xor" ||
                nome == "shl" || nome == "shr" || nome == "clt" ||
                nome == "cgt" || nome == "cge" || nome == "cle")
            {
                return -1; // pop 2, push 1 = -1
            }

            // Conversion operations (pop 1, push 1)
            if (nome.StartsWith("conv.") || nome == "ldind.i4" ||
                nome == "ldind.i8" || nome == "ldind.r4" || nome == "ldind.r8")
            {
                return 0; // pop 1, push 1 = 0
            }

            // Branch operations (pop 1 if conditional)
            if (nome.StartsWith("br") || nome.StartsWith("beq") ||
                nome.StartsWith("bne") || nome.StartsWith("blt") ||
                nome.StartsWith("bgt") || nome.StartsWith("ble") ||
                nome.StartsWith("bge") || nome == "brfalse" || nome == "brtrue")
            {
                if (nome == "br" || nome == "br.s")
                    return 0; // Unconditional branch
                return -1; // Conditional branches pop 1 or 2
            }

            // Default: assume 0 delta (conservative)
            return 0;
        }

        /// <summary>
        /// Valida se o IL mantém integridade de stack para exception handling
        /// </summary>
        public static bool ValidarIntegridade(IList<Instruction> instructions)
        {
            try
            {
                CalcularStackDelta(instructions);
                return true;
            }
            catch (InvalidOperationException)
            {
                return false;
            }
        }
    }
}
