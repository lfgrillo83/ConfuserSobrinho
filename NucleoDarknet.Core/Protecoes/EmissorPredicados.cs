using System;
using System.Collections.Generic;
using dnlib.DotNet.Emit;
using static NucleoDarknet.Core.Protecoes.PredicadoOpacoManager;

namespace NucleoDarknet.Core.Protecoes
{
    /// <summary>
    /// Traduz uma <see cref="DefinicaoPredicado"/> em instruções IL reais.
    ///
    /// O <see cref="PredicadoOpacoManager"/> apenas registra predicados (metadados:
    /// id, tipo, resultado esperado). Quem converte esse registro em IL executável
    /// é esta classe.
    ///
    /// CONTRATO (respeitado por todos os tipos de predicado):
    ///
    ///   1. Efeito líquido na pilha = +1, deixando um int32 (0 ou 1) no topo.
    ///      Assim o chamador pode encadear diretamente um brtrue/brfalse.
    ///
    ///   2. O IL emitido é INDEPENDENTE DO CONTEXTO DO MÉTODO: não usa ldarg,
    ///      não usa variáveis locais e não referencia tipos/métodos externos.
    ///      Isso é essencial porque a injeção de junk code insere predicados em
    ///      posições arbitrárias de métodos arbitrários — inclusive métodos
    ///      estáticos sem parâmetros, onde um `ldarg.0` seria IL inválido.
    ///
    ///   3. Nenhuma instrução emitida é um alvo de desvio (branch target), então
    ///      a sequência pode ser inserida em qualquer offset sem corrigir desvios.
    ///
    /// LIMITAÇÃO CONHECIDA (a tratar em fase posterior): estes predicados são
    /// opacos para leitura humana e para decompiladores ingênuos, mas resistem
    /// mal a propagação de constantes — um otimizador que faça constant folding
    /// reduz `ldc.i4.1; ldc.i4.1; ceq` a `true`. Opacidade forte exige estado de
    /// runtime (campos, chamadas) que a análise estática não consiga resolver.
    /// </summary>
    public class EmissorPredicados
    {
        /// <summary>
        /// Emite as instruções IL correspondentes a um predicado registrado.
        /// </summary>
        /// <exception cref="ArgumentNullException">definicao é nula</exception>
        /// <exception cref="NotSupportedException">tipo de predicado desconhecido</exception>
        public IList<Instruction> Emitir(DefinicaoPredicado definicao)
        {
            if (definicao == null)
                throw new ArgumentNullException(nameof(definicao));

            switch (definicao.Tipo)
            {
                case TipoPredicado.AlwaysTrue:
                case TipoPredicado.AlwaysFalse:
                    return EmitirComparacaoConstante(definicao);

                case TipoPredicado.MathematicalIdentity:
                    return EmitirIdentidade(definicao);

                case TipoPredicado.ArrayComparison:
                    return EmitirComparacaoArray(definicao);

                case TipoPredicado.TypeCasting:
                    return EmitirConversaoTipo(definicao);

                default:
                    throw new NotSupportedException(
                        $"Tipo de predicado não suportado pelo emissor: {definicao.Tipo}");
            }
        }

        /// <summary>
        /// AlwaysTrue  → (1 == 1) → 1
        /// AlwaysFalse → (1 == 2) → 0
        ///
        /// Emite a forma comparativa (ldc/ldc/ceq) em vez de uma constante nua,
        /// que é o padrão documentado na Semana 5 e não se reduz a um único
        /// `ldc.i4` na leitura do IL.
        /// </summary>
        private static IList<Instruction> EmitirComparacaoConstante(DefinicaoPredicado def)
        {
            int v1 = ConverterParaInt(def.Valor1, def.Tipo == TipoPredicado.AlwaysFalse ? 1 : 1);
            int v2 = ConverterParaInt(def.Valor2, def.Tipo == TipoPredicado.AlwaysFalse ? 2 : 1);

            return new List<Instruction>
            {
                Instruction.CreateLdcI4(v1),
                Instruction.CreateLdcI4(v2),
                Instruction.Create(OpCodes.Ceq)
            };
        }

        /// <summary>
        /// MathematicalIdentity → (x == x) → sempre 1
        ///
        /// Usa `dup` em vez de dois `ldarg`: o valor é carregado uma vez e
        /// duplicado, o que produz a mesma semântica de identidade sem depender
        /// da assinatura do método hospedeiro (ver contrato, item 2).
        /// </summary>
        private static IList<Instruction> EmitirIdentidade(DefinicaoPredicado def)
        {
            int valor = ConverterParaInt(def.Valor1, 0);

            return new List<Instruction>
            {
                Instruction.CreateLdcI4(valor),
                Instruction.Create(OpCodes.Dup),
                Instruction.Create(OpCodes.Ceq)
            };
        }

        /// <summary>
        /// ArrayComparison → compara os arrays elemento a elemento.
        ///
        /// Os arrays são conhecidos em tempo de ofuscação, então a comparação é
        /// desenrolada em uma cadeia de `ceq` combinados por `and`, sem alocar
        /// array algum em runtime e sem exigir um método auxiliar injetado no
        /// módulo. O resultado confere com
        /// <see cref="DefinicaoPredicado.ResultadoEsperado"/>.
        /// </summary>
        private static IList<Instruction> EmitirComparacaoArray(DefinicaoPredicado def)
        {
            var a1 = def.Valor1 as int[];
            var a2 = def.Valor2 as int[];

            if (a1 == null || a2 == null)
                throw new NotSupportedException(
                    $"Predicado '{def.Id}': ArrayComparison exige int[] em Valor1 e Valor2");

            // Comprimentos distintos: a comparação é falsa. Emite a própria
            // comparação de comprimentos, que avalia para 0.
            if (a1.Length != a2.Length)
            {
                return new List<Instruction>
                {
                    Instruction.CreateLdcI4(a1.Length),
                    Instruction.CreateLdcI4(a2.Length),
                    Instruction.Create(OpCodes.Ceq)
                };
            }

            // Arrays vazios são vacuosamente iguais → 1.
            if (a1.Length == 0)
            {
                return new List<Instruction>
                {
                    Instruction.CreateLdcI4(0),
                    Instruction.CreateLdcI4(0),
                    Instruction.Create(OpCodes.Ceq)
                };
            }

            var instrucoes = new List<Instruction>();

            for (int i = 0; i < a1.Length; i++)
            {
                instrucoes.Add(Instruction.CreateLdcI4(a1[i]));
                instrucoes.Add(Instruction.CreateLdcI4(a2[i]));
                instrucoes.Add(Instruction.Create(OpCodes.Ceq));

                // A partir do segundo elemento, combina com o acumulado.
                // Mantém a pilha em +1 ao final de cada iteração.
                if (i > 0)
                    instrucoes.Add(Instruction.Create(OpCodes.And));
            }

            return instrucoes;
        }

        /// <summary>
        /// TypeCasting → (int)(long)x == x → sempre 1
        ///
        /// Faz o valor transitar por int64 e voltar para int32. O resultado é
        /// previsível, mas obriga quem analisa a raciocinar sobre conversões.
        /// Usa conv.i8/conv.i4 em vez de box/unbox para não precisar de
        /// referência a System.Int32 (ver contrato, item 2).
        /// </summary>
        private static IList<Instruction> EmitirConversaoTipo(DefinicaoPredicado def)
        {
            int valor = ConverterParaInt(def.Valor1, 0);

            return new List<Instruction>
            {
                Instruction.CreateLdcI4(valor),
                Instruction.Create(OpCodes.Conv_I8),
                Instruction.Create(OpCodes.Conv_I4),
                Instruction.CreateLdcI4(valor),
                Instruction.Create(OpCodes.Ceq)
            };
        }

        private static int ConverterParaInt(object? valor, int padrao)
        {
            if (valor is int i)
                return i;

            try
            {
                return valor == null ? padrao : Convert.ToInt32(valor);
            }
            catch (Exception)
            {
                return padrao;
            }
        }

        /// <summary>
        /// Calcula o efeito líquido de uma sequência na pilha de avaliação.
        /// Usado nos testes para verificar o item 1 do contrato (deve ser +1).
        /// </summary>
        public static int CalcularEfeitoPilha(IEnumerable<Instruction> instrucoes)
        {
            if (instrucoes == null)
                throw new ArgumentNullException(nameof(instrucoes));

            int efeito = 0;
            foreach (var instrucao in instrucoes)
            {
                instrucao.CalculateStackUsage(out int push, out int pop);
                efeito += push - pop;
            }
            return efeito;
        }
    }
}
