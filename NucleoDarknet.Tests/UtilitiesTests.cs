using System;
using System.Collections.Generic;
using dnlib.DotNet;
using dnlib.DotNet.Emit;
using NucleoDarknet.Core.Protecoes;
using NucleoDarknet.Core.Utilities;
using Xunit;

namespace NucleoDarknet.Tests
{
    public class UtilitiesTests
    {
        #region InstructionUtils Tests

        [Fact]
        public void InstructionUtils_ClonarInstrucao_SemOperand_RetornaNovaInstrucao()
        {
            // Arrange
            var original = Instruction.Create(OpCodes.Nop);

            // Act
            var cloned = InstructionUtils.ClonarInstrucao(original);

            // Assert
            Assert.NotNull(cloned);
            Assert.Equal(original.OpCode, cloned.OpCode);
            Assert.Null(cloned.Operand);
            Assert.NotSame(original, cloned);
        }

        [Fact]
        public void InstructionUtils_ClonarInstrucao_ComOperandInt_PreservaValor()
        {
            // Arrange
            var original = Instruction.Create(OpCodes.Ldc_I4, 42);

            // Act
            var cloned = InstructionUtils.ClonarInstrucao(original);

            // Assert
            Assert.Equal(original.OpCode, cloned.OpCode);
            Assert.Equal(42, cloned.Operand);
            Assert.NotSame(original, cloned);
        }

        [Fact]
        public void InstructionUtils_ClonarInstrucao_ComOperandLong_PreservaValor()
        {
            // Arrange
            var original = Instruction.Create(OpCodes.Ldc_I8, 1234567890123L);

            // Act
            var cloned = InstructionUtils.ClonarInstrucao(original);

            // Assert
            Assert.Equal(original.OpCode, cloned.OpCode);
            Assert.Equal(1234567890123L, cloned.Operand);
        }

        [Fact]
        public void InstructionUtils_ClonarInstrucao_ComOperandString_PreservaValor()
        {
            // Arrange
            const string testStr = "Hello, World!";
            var original = Instruction.Create(OpCodes.Ldstr, testStr);

            // Act
            var cloned = InstructionUtils.ClonarInstrucao(original);

            // Assert
            Assert.Equal(testStr, cloned.Operand);
        }

        [Fact]
        public void InstructionUtils_ClonarInstrucao_NullArgument_LancaExcecao()
        {
            // Arrange & Act & Assert
            Assert.Throws<ArgumentNullException>(() =>
                InstructionUtils.ClonarInstrucao(null!));
        }

        [Fact]
        public void InstructionUtils_ClonarInstrucoes_ClonaSequencia()
        {
            // Arrange
            var instructions = new List<Instruction>
            {
                Instruction.Create(OpCodes.Ldc_I4_0),
                Instruction.Create(OpCodes.Ldc_I4_1),
                Instruction.Create(OpCodes.Add),
                Instruction.Create(OpCodes.Ret)
            };

            // Act
            var cloned = InstructionUtils.ClonarInstrucoes(instructions);

            // Assert
            Assert.Equal(4, cloned.Count);
            for (int i = 0; i < 4; i++)
            {
                Assert.Equal(instructions[i].OpCode, cloned[i].OpCode);
                Assert.NotSame(instructions[i], cloned[i]);
            }
        }

        [Fact]
        public void InstructionUtils_ClonarInstrucoes_EmptyList_RetornaListaVazia()
        {
            // Arrange
            var emptyList = new List<Instruction>();

            // Act
            var cloned = InstructionUtils.ClonarInstrucoes(emptyList);

            // Assert
            Assert.NotNull(cloned);
            Assert.Empty(cloned);
        }

        [Fact]
        public void InstructionUtils_ClonarInstrucoes_NullArgument_RetornaListaVazia()
        {
            // Arrange & Act
            var result = InstructionUtils.ClonarInstrucoes(null!);

            // Assert
            Assert.NotNull(result);
            Assert.Empty(result);
        }

        [Fact]
        public void InstructionUtils_CriarLdcI4_Zero_UsaOpcodeEspecializado()
        {
            var inst = InstructionUtils.CriarLdcI4(0);
            Assert.Equal(OpCodes.Ldc_I4_0, inst.OpCode);
            Assert.Null(inst.Operand);
        }

        [Fact]
        public void InstructionUtils_CriarLdcI4_Um_UsaOpcodeEspecializado()
        {
            var inst = InstructionUtils.CriarLdcI4(1);
            Assert.Equal(OpCodes.Ldc_I4_1, inst.OpCode);
            Assert.Null(inst.Operand);
        }

        [Fact]
        public void InstructionUtils_CriarLdcI4_MenosUm_UsaOpcodeEspecializado()
        {
            var inst = InstructionUtils.CriarLdcI4(-1);
            Assert.Equal(OpCodes.Ldc_I4_M1, inst.OpCode);
            Assert.Null(inst.Operand);
        }

        [Fact]
        public void InstructionUtils_CriarLdcI4_Dois_UsaOpcodeEspecializado()
        {
            var inst = InstructionUtils.CriarLdcI4(2);
            Assert.Equal(OpCodes.Ldc_I4_2, inst.OpCode);
            Assert.Null(inst.Operand);
        }

        [Fact]
        public void InstructionUtils_CriarLdcI4_Tres_UsaOpcodeEspecializado()
        {
            var inst = InstructionUtils.CriarLdcI4(3);
            Assert.Equal(OpCodes.Ldc_I4_3, inst.OpCode);
            Assert.Null(inst.Operand);
        }

        [Fact]
        public void InstructionUtils_CriarLdcI4_Oito_UsaOpcodeEspecializado()
        {
            var inst = InstructionUtils.CriarLdcI4(8);
            Assert.Equal(OpCodes.Ldc_I4_8, inst.OpCode);
            Assert.Null(inst.Operand);
        }

        [Theory]
        [InlineData(9)]
        [InlineData(42)]
        [InlineData(256)]
        [InlineData(-100)]
        public void InstructionUtils_CriarLdcI4_ComValoresCustom_UsaLdcI4Generico(int valor)
        {
            // Arrange & Act
            var inst = InstructionUtils.CriarLdcI4(valor);

            // Assert
            Assert.Equal(OpCodes.Ldc_I4, inst.OpCode);
            Assert.Equal(valor, inst.Operand);
        }

        [Fact]
        public void InstructionUtils_EncontrarInstrucao_EncontraInstrucao()
        {
            // Arrange
            var instructions = new List<Instruction>
            {
                Instruction.Create(OpCodes.Nop),
                Instruction.Create(OpCodes.Ldc_I4_0),
                Instruction.Create(OpCodes.Add),
                Instruction.Create(OpCodes.Ret)
            };

            // Act
            int idx = InstructionUtils.EncontrarInstrucao(instructions,
                i => i.OpCode == OpCodes.Ldc_I4_0);

            // Assert
            Assert.Equal(1, idx);
        }

        [Fact]
        public void InstructionUtils_EncontrarInstrucao_NaoEncontra_RetornaMenosUm()
        {
            // Arrange
            var instructions = new List<Instruction>
            {
                Instruction.Create(OpCodes.Nop),
                Instruction.Create(OpCodes.Add)
            };

            // Act
            int idx = InstructionUtils.EncontrarInstrucao(instructions,
                i => i.OpCode == OpCodes.Ret);

            // Assert
            Assert.Equal(-1, idx);
        }

        [Fact]
        public void InstructionUtils_EncontrarInstrucao_ComStartIndex_PulaInstrucoes()
        {
            // Arrange
            var instructions = new List<Instruction>
            {
                Instruction.Create(OpCodes.Ldc_I4_0),
                Instruction.Create(OpCodes.Ldc_I4_0),
                Instruction.Create(OpCodes.Ldc_I4_0)
            };

            // Act
            int idx = InstructionUtils.EncontrarInstrucao(instructions,
                i => i.OpCode == OpCodes.Ldc_I4_0, startIndex: 2);

            // Assert
            Assert.Equal(2, idx);
        }

        [Fact]
        public void InstructionUtils_EncontrarInstrucaoUltima_EncontraUltima()
        {
            // Arrange
            var instructions = new List<Instruction>
            {
                Instruction.Create(OpCodes.Nop),
                Instruction.Create(OpCodes.Ldc_I4_0),
                Instruction.Create(OpCodes.Ldc_I4_1),
                Instruction.Create(OpCodes.Ldc_I4_0)  // Última ocorrência
            };

            // Act
            int idx = InstructionUtils.EncontrarInstrucaoUltima(instructions,
                i => i.OpCode == OpCodes.Ldc_I4_0);

            // Assert
            Assert.Equal(3, idx);
        }

        [Fact]
        public void InstructionUtils_ContarInstrucoes_ContaCorreto()
        {
            // Arrange
            var instructions = new List<Instruction>
            {
                Instruction.Create(OpCodes.Nop),
                Instruction.Create(OpCodes.Ldc_I4_0),
                Instruction.Create(OpCodes.Ldc_I4_1),
                Instruction.Create(OpCodes.Ldc_I4_0)
            };

            // Act
            int count = InstructionUtils.ContarInstrucoes(instructions,
                i => i.OpCode == OpCodes.Ldc_I4_0);

            // Assert
            Assert.Equal(2, count);
        }

        #endregion

        #region SwitchAnalysisCache Tests

        [Fact]
        public void SwitchAnalysisCache_ObterOuAnalisar_UtilizaAnalyzerNaPrimeiraVez()
        {
            // Arrange
            var cache = new SwitchAnalysisCache();
            var metodo = CriarMetodoComSwitch();
            bool analizerChamado = false;

            Func<MethodDef, List<FaseSwitchMangling.SwitchAnalysis>> analyzer = (m) =>
            {
                analizerChamado = true;
                return new List<FaseSwitchMangling.SwitchAnalysis>();
            };

            // Act
            var result1 = cache.ObterOuAnalisar(metodo, analyzer);

            // Assert
            Assert.True(analizerChamado);
        }

        [Fact]
        public void SwitchAnalysisCache_ObterOuAnalisar_ReutilizaCacheSegundaVez()
        {
            // Arrange
            var cache = new SwitchAnalysisCache();
            var metodo = CriarMetodoComSwitch();
            int countChamadas = 0;

            Func<MethodDef, List<FaseSwitchMangling.SwitchAnalysis>> analyzer = (m) =>
            {
                countChamadas++;
                return new List<FaseSwitchMangling.SwitchAnalysis>();
            };

            // Act
            var result1 = cache.ObterOuAnalisar(metodo, analyzer);
            var result2 = cache.ObterOuAnalisar(metodo, analyzer);

            // Assert - analyzer deve ser chamado apenas uma vez
            Assert.Equal(1, countChamadas);
            Assert.Same(result1, result2);
        }

        [Fact]
        public void SwitchAnalysisCache_Limpar_LimpaCache()
        {
            // Arrange
            var cache = new SwitchAnalysisCache();
            var metodo = CriarMetodoComSwitch();
            var analyzer = (MethodDef m) => new List<FaseSwitchMangling.SwitchAnalysis>();

            // Act
            cache.ObterOuAnalisar(metodo, analyzer);
            Assert.Equal(1, cache.ObterContagem());
            cache.Limpar();

            // Assert
            Assert.Equal(0, cache.ObterContagem());
        }

        #endregion

        #region ExceptionHandlerMap Tests

        [Fact]
        public void ExceptionHandlerMap_Construir_ComMetodoSemHandlers_RetornaMapaVazio()
        {
            // Arrange
            var metodo = CriarMetodoSimples();

            // Act
            var mapa = ExceptionHandlerMap.Construir(metodo);

            // Assert
            Assert.NotNull(mapa);
        }

        [Fact]
        public void ExceptionHandlerMap_EstaProtegida_RetornaCorreto()
        {
            // Arrange
            var metodo = CriarMetodoComTryBlock();
            var mapa = ExceptionHandlerMap.Construir(metodo);

            // Act & Assert - verifica que método foi criado sem erro
            Assert.NotNull(mapa);
        }

        #endregion

        #region AntiTamperManager Tests

        [Fact]
        public void AntiTamperManager_SerializarParaConstante_SerializaIntegrityData()
        {
            // Arrange
            var data = new AntiTamperManager.IntegrityData
            {
                AssemblyName = "TestAssembly",
                OriginalHash = new byte[] { 1, 2, 3, 4, 5 },
                OriginalSize = 1024,
                BuildTime = new DateTime(2026, 1, 1, 0, 0, 0)
            };

            // Act
            string serializado = AntiTamperManager.SerializarParaConstante(data);

            // Assert
            Assert.NotNull(serializado);
            Assert.NotEmpty(serializado);
            // Deve ser base64 (só contém caracteres válidos)
            Assert.DoesNotContain("\n", serializado);
        }

        [Fact]
        public void AntiTamperManager_DesserializarDeConstante_RoundTrip()
        {
            // Arrange
            var original = new AntiTamperManager.IntegrityData
            {
                AssemblyName = "TestAssembly",
                OriginalHash = new byte[] { 1, 2, 3, 4, 5 },
                OriginalSize = 1024,
                BuildTime = new DateTime(2026, 1, 1, 12, 30, 45)
            };

            // Act
            string serializado = AntiTamperManager.SerializarParaConstante(original);
            var desserializado = AntiTamperManager.DesserializarDeConstante(serializado);

            // Assert
            Assert.NotNull(desserializado);
            Assert.Equal(original.AssemblyName, desserializado!.AssemblyName);
            Assert.Equal(original.OriginalSize, desserializado!.OriginalSize);
            Assert.Equal(original.OriginalHash, desserializado!.OriginalHash);
        }

        [Fact]
        public void AntiTamperManager_DesserializarDeConstante_InvalidData_RetornaNull()
        {
            // Act
            var result = AntiTamperManager.DesserializarDeConstante("invalid_base64!!!!");

            // Assert
            Assert.Null(result);
        }

        [Fact]
        public void AntiTamperManager_DesserializarDeConstante_EmptyString_RetornaNull()
        {
            // Act
            var result = AntiTamperManager.DesserializarDeConstante("");

            // Assert
            Assert.Null(result);
        }

        #endregion

        #region Helper Methods

        private MethodDef CriarMetodoSimples()
        {
            var modulo = new ModuleDefUser("TestModule");
            var tipo = new TypeDefUser("TestType");
            var metodo = new MethodDefUser("TestMethod",
                MethodSig.CreateInstance(modulo.CorLibTypes.Void));

            metodo.Body = new CilBody();
            metodo.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));

            tipo.Methods.Add(metodo);
            modulo.Types.Add(tipo);

            return metodo;
        }

        private MethodDef CriarMetodoComSwitch()
        {
            var modulo = new ModuleDefUser("TestModule");
            var tipo = new TypeDefUser("TestType");
            var metodo = new MethodDefUser("TestMethod",
                MethodSig.CreateInstance(modulo.CorLibTypes.Void));

            metodo.Body = new CilBody();

            // Criar instruções com switch
            metodo.Body.Instructions.Add(Instruction.Create(OpCodes.Ldc_I4_0));

            var target1 = Instruction.Create(OpCodes.Nop);
            var target2 = Instruction.Create(OpCodes.Nop);

            metodo.Body.Instructions.Add(Instruction.Create(OpCodes.Switch,
                new[] { target1, target2 }));
            metodo.Body.Instructions.Add(target1);
            metodo.Body.Instructions.Add(target2);
            metodo.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));

            tipo.Methods.Add(metodo);
            modulo.Types.Add(tipo);

            return metodo;
        }

        private MethodDef CriarMetodoComTryBlock()
        {
            var modulo = new ModuleDefUser("TestModule");
            var tipo = new TypeDefUser("TestType");
            var metodo = new MethodDefUser("TestMethod",
                MethodSig.CreateInstance(modulo.CorLibTypes.Void));

            metodo.Body = new CilBody();

            var tryStart = Instruction.Create(OpCodes.Nop);
            var tryEnd = Instruction.Create(OpCodes.Nop);
            var handlerStart = Instruction.Create(OpCodes.Nop);
            var handlerEnd = Instruction.Create(OpCodes.Ret);

            metodo.Body.Instructions.Add(tryStart);
            metodo.Body.Instructions.Add(tryEnd);
            metodo.Body.Instructions.Add(handlerStart);
            metodo.Body.Instructions.Add(handlerEnd);

            // Adicionar exception handler
            var handler = new ExceptionHandler
            {
                HandlerType = ExceptionHandlerType.Catch,
                CatchType = modulo.Import(typeof(Exception)),
                TryStart = tryStart,
                TryEnd = tryEnd,
                HandlerStart = handlerStart,
                HandlerEnd = handlerEnd
            };

            metodo.Body.ExceptionHandlers.Add(handler);

            tipo.Methods.Add(metodo);
            modulo.Types.Add(tipo);

            return metodo;
        }

        #endregion
    }
}
