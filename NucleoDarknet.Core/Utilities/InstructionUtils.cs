using System;
using System.Collections.Generic;
using dnlib.DotNet.Emit;

namespace NucleoDarknet.Core.Utilities
{
    /// <summary>
    /// Utilidades para manipulação de instruções IL
    /// Centraliza operações comuns de clonagem e criação de instruções
    /// </summary>
    public static class InstructionUtils
    {
        /// <summary>
        /// Clona uma instrução preservando opcode e operand
        /// </summary>
        public static Instruction ClonarInstrucao(Instruction inst)
        {
            if (inst == null)
                throw new ArgumentNullException(nameof(inst));

            // Instruções sem operand
            if (inst.Operand == null)
                return Instruction.Create(inst.OpCode);

            // Instruções com operand simples (tipos primitivos)
            if (inst.Operand is int intVal)
                return Instruction.Create(inst.OpCode, intVal);
            if (inst.Operand is long longVal)
                return Instruction.Create(inst.OpCode, longVal);
            if (inst.Operand is float floatVal)
                return Instruction.Create(inst.OpCode, floatVal);
            if (inst.Operand is double doubleVal)
                return Instruction.Create(inst.OpCode, doubleVal);
            if (inst.Operand is string strVal)
                return Instruction.Create(inst.OpCode, strVal);

            // Instruções com operand complexo (Method, Type, Field)
            // Reutilizar a mesma instrução (não clonamos referencias)
            return inst;
        }

        /// <summary>
        /// Clona uma sequência de instruções
        /// </summary>
        public static List<Instruction> ClonarInstrucoes(IEnumerable<Instruction> instrucoes)
        {
            var resultado = new List<Instruction>();
            if (instrucoes == null)
                return resultado;

            foreach (var inst in instrucoes)
            {
                resultado.Add(ClonarInstrucao(inst));
            }

            return resultado;
        }

        /// <summary>
        /// Cria instrução de carregamento de constante inteira
        /// Otimizado para constantes comuns (0, 1, -1, 2-8)
        /// Reduz alocações usando opcodes especializados
        /// </summary>
        public static Instruction CriarLdcI4(int valor)
        {
            // Usar if-chain em vez de switch para evitar transformação por FaseSwitchMangling
            if (valor == 0) return Instruction.Create(OpCodes.Ldc_I4_0);
            if (valor == 1) return Instruction.Create(OpCodes.Ldc_I4_1);
            if (valor == -1) return Instruction.Create(OpCodes.Ldc_I4_M1);
            if (valor == 2) return Instruction.Create(OpCodes.Ldc_I4_2);
            if (valor == 3) return Instruction.Create(OpCodes.Ldc_I4_3);
            if (valor == 4) return Instruction.Create(OpCodes.Ldc_I4_4);
            if (valor == 5) return Instruction.Create(OpCodes.Ldc_I4_5);
            if (valor == 6) return Instruction.Create(OpCodes.Ldc_I4_6);
            if (valor == 7) return Instruction.Create(OpCodes.Ldc_I4_7);
            if (valor == 8) return Instruction.Create(OpCodes.Ldc_I4_8);

            return Instruction.Create(OpCodes.Ldc_I4, valor);
        }

        /// <summary>
        /// Localiza primeira instrução que satisfaz predicado
        /// Retorna índice ou -1 se não encontrada
        /// </summary>
        public static int EncontrarInstrucao(IList<Instruction> instructions,
            Func<Instruction, bool> predicate, int startIndex = 0)
        {
            if (instructions == null)
                throw new ArgumentNullException(nameof(instructions));
            if (predicate == null)
                throw new ArgumentNullException(nameof(predicate));

            for (int i = startIndex; i < instructions.Count; i++)
            {
                if (predicate(instructions[i]))
                    return i;
            }

            return -1;
        }

        /// <summary>
        /// Localiza última instrução que satisfaz predicado
        /// Útil para análise retrospectiva
        /// </summary>
        public static int EncontrarInstrucaoUltima(IList<Instruction> instructions,
            Func<Instruction, bool> predicate)
        {
            if (instructions == null)
                throw new ArgumentNullException(nameof(instructions));
            if (predicate == null)
                throw new ArgumentNullException(nameof(predicate));

            for (int i = instructions.Count - 1; i >= 0; i--)
            {
                if (predicate(instructions[i]))
                    return i;
            }

            return -1;
        }

        /// <summary>
        /// Conta instruções que satisfazem predicado
        /// </summary>
        public static int ContarInstrucoes(IList<Instruction> instructions,
            Func<Instruction, bool> predicate)
        {
            if (instructions == null)
                throw new ArgumentNullException(nameof(instructions));
            if (predicate == null)
                throw new ArgumentNullException(nameof(predicate));

            int count = 0;
            foreach (var inst in instructions)
            {
                if (predicate(inst))
                    count++;
            }

            return count;
        }
    }
}
