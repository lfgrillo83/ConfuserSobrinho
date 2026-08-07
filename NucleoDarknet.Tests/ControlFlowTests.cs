using System;
using System.Collections.Generic;
using NucleoDarknet.Core;
using NucleoDarknet.Core.API;
using NucleoDarknet.Core.Protecoes;
using Xunit;

namespace NucleoDarknet.Tests
{
    public class ControlFlowTests
    {
        // ============ Testes de PredicadoOpacoManager ============

        [Fact]
        public void PredicadoOpacoManager_CriarPredicadoVerdadeiro_DeveRetornarID()
        {
            // Arrange
            var manager = new PredicadoOpacoManager();

            // Act
            var id = manager.CriarPredicadoVerdadeiro();

            // Assert
            Assert.NotNull(id);
            Assert.StartsWith("pred_true_", id);
            Assert.Equal(1, manager.ContarPredicados());
        }

        [Fact]
        public void PredicadoOpacoManager_CriarPredicadoFalso_DeveRetornarID()
        {
            // Arrange
            var manager = new PredicadoOpacoManager();

            // Act
            var id = manager.CriarPredicadoFalso();

            // Assert
            Assert.NotNull(id);
            Assert.StartsWith("pred_false_", id);
            Assert.Equal(1, manager.ContarPredicados());
        }

        [Fact]
        public void PredicadoOpacoManager_CriarPredicadoIdentidade_DeveSerVerdadeiro()
        {
            // Arrange
            var manager = new PredicadoOpacoManager();

            // Act
            var id = manager.CriarPredicadoIdentidade(42);
            var resultado = manager.ObterResultado(id);

            // Assert
            Assert.Equal(1, resultado); // Sempre verdadeiro
        }

        [Fact]
        public void PredicadoOpacoManager_ObterPredicado_DeveRetornarDefinicao()
        {
            // Arrange
            var manager = new PredicadoOpacoManager();
            var id = manager.CriarPredicadoVerdadeiro();

            // Act
            var predicado = manager.ObterPredicado(id);

            // Assert
            Assert.NotNull(predicado);
            Assert.Equal(id, predicado!.Id);
            Assert.Equal(PredicadoOpacoManager.TipoPredicado.AlwaysTrue, predicado!.Tipo);
        }

        [Fact]
        public void PredicadoOpacoManager_CriarMultiplos_DeveIncrementarContador()
        {
            // Arrange
            var manager = new PredicadoOpacoManager();

            // Act
            manager.CriarPredicadoVerdadeiro();
            manager.CriarPredicadoVerdadeiro();
            manager.CriarPredicadoFalso();
            manager.CriarPredicadoIdentidade(10);

            // Assert
            Assert.Equal(4, manager.ContarPredicados());
        }

        [Fact]
        public void PredicadoOpacoManager_Limpar_DeveZerarContador()
        {
            // Arrange
            var manager = new PredicadoOpacoManager();
            manager.CriarPredicadoVerdadeiro();
            manager.CriarPredicadoFalso();
            Assert.Equal(2, manager.ContarPredicados());

            // Act
            manager.Limpar();

            // Assert
            Assert.Equal(0, manager.ContarPredicados());
        }

        [Fact]
        public void PredicadoOpacoManager_ObterTodos_DeveRetornarLista()
        {
            // Arrange
            var manager = new PredicadoOpacoManager();
            manager.CriarPredicadoVerdadeiro();
            manager.CriarPredicadoFalso();

            // Act
            var todos = manager.ObterTodos();

            // Assert
            Assert.NotNull(todos);
            var lista = new List<PredicadoOpacoManager.DefinicaoPredicado>(todos);
            Assert.Equal(2, lista.Count);
        }

        [Fact]
        public void PredicadoOpacoManager_CriarPredicadoArrayComparacao_DeveDetectarIgualdade()
        {
            // Arrange
            var manager = new PredicadoOpacoManager();
            var array1 = new[] { 1, 2, 3 };
            var array2 = new[] { 1, 2, 3 };

            // Act
            var id = manager.CriarPredicadoArrayComparacao(array1, array2);
            var resultado = manager.ObterResultado(id);

            // Assert
            Assert.Equal(1, resultado); // Arrays iguais → verdadeiro
        }

        [Fact]
        public void PredicadoOpacoManager_CriarPredicadoArrayComparacao_DeveDetectarDiferenca()
        {
            // Arrange
            var manager = new PredicadoOpacoManager();
            var array1 = new[] { 1, 2, 3 };
            var array2 = new[] { 1, 2, 4 };

            // Act
            var id = manager.CriarPredicadoArrayComparacao(array1, array2);
            var resultado = manager.ObterResultado(id);

            // Assert
            Assert.Equal(0, resultado); // Arrays diferentes → falso
        }

        // ============ Testes de ControlFlowProtecao ============

        [Fact]
        public void ControlFlowProtecao_Propriedades_DeveTermValoresCertos()
        {
            // Arrange & Act
            var protecao = new ControlFlowProtecao();

            // Assert
            Assert.Equal("ki.controlflow", protecao.Id);
            Assert.NotNull(protecao.Nome);
            Assert.NotNull(protecao.Descricao);
            Assert.Equal(PresetProtecao.Agressivo, protecao.Preset);
        }

        [Fact]
        public void ControlFlowProtecao_Inicializar_DeveCriarPredicados()
        {
            // Arrange
            var protecao = new ControlFlowProtecao();
            var contexto = new ContextoExecucao();

            // Act
            protecao.Inicializar(contexto);

            // Assert
            var predicados = protecao.ObterPredicados();
            Assert.NotNull(predicados);
        }

        [Fact]
        public void ControlFlowProtecao_ConfigurarPipeline_DeveAdicionarFases()
        {
            // Arrange
            var protecao = new ControlFlowProtecao();
            var contexto = new ContextoExecucao();
            var pipeline = new PipelineProtecoes(contexto);

            // Act
            protecao.Inicializar(contexto);
            protecao.ConfigurarPipeline(pipeline);

            // Assert
            var fases = pipeline.ObterFases(EtapaExecutacao.OtimizarMetodos);
            Assert.NotEmpty(fases);
            // Deve ter 2 fases: SwitchMangling + JunkCodeInjection
            Assert.True(fases.Count >= 2);
        }

        [Fact]
        public void ControlFlowProtecao_ConfigurarInjeccaoJunk_DeveAceitar()
        {
            // Arrange
            var protecao = new ControlFlowProtecao();

            // Act & Assert
            protecao.ConfigurarInjeccaoJunk(true);
            protecao.ConfigurarInjeccaoJunk(false);
        }

        // ============ Testes de Integração ============

        [Fact]
        public void ControlFlow_IntegracaoPipeline_DeveExecutarComSucesso()
        {
            // Arrange
            var protecao = new ControlFlowProtecao();
            var contexto = new ContextoExecucao();
            var pipeline = new PipelineProtecoes(contexto);

            // Act
            protecao.Inicializar(contexto);
            protecao.ConfigurarPipeline(pipeline);

            var alvos = new List<object> { new object(), new object() };

            // Assert - não deve lançar exceção
            pipeline.ExecutarEtapa(EtapaExecutacao.OtimizarMetodos, alvos);
        }

        [Fact]
        public void ControlFlow_DuasProtecoes_DeveExecutarAmbasSemConflitos()
        {
            // Arrange
            var protecao1 = new RenomingProtecao();
            var protecao2 = new ControlFlowProtecao();
            var contexto = new ContextoExecucao();
            var pipeline = new PipelineProtecoes(contexto);

            // Act
            protecao1.Inicializar(contexto);
            protecao1.ConfigurarPipeline(pipeline);

            protecao2.Inicializar(contexto);
            protecao2.ConfigurarPipeline(pipeline);

            var alvos = new List<object> { new object() };

            // Assert - executar ambas as etapas
            pipeline.ExecutarEtapa(EtapaExecutacao.ProcessarModulo, alvos);
            pipeline.ExecutarEtapa(EtapaExecutacao.OtimizarMetodos, alvos);
        }

        [Fact]
        public void ControlFlow_PredicadoComResultadoFalso_DeveSerInexecutavel()
        {
            // Arrange
            var manager = new PredicadoOpacoManager();

            // Act
            var predicadoFalso = manager.CriarPredicadoFalso();
            var resultado = manager.ObterResultado(predicadoFalso);

            // Assert
            Assert.Equal(0, resultado); // Nunca executa
        }

        [Fact]
        public void ControlFlow_PredicadosMultiplos_DeveManterIndependencia()
        {
            // Arrange
            var manager = new PredicadoOpacoManager();

            // Act
            var pred1 = manager.CriarPredicadoVerdadeiro();
            var pred2 = manager.CriarPredicadoFalso();
            var pred3 = manager.CriarPredicadoIdentidade(100);

            var res1 = manager.ObterResultado(pred1);
            var res2 = manager.ObterResultado(pred2);
            var res3 = manager.ObterResultado(pred3);

            // Assert
            Assert.Equal(1, res1);
            Assert.Equal(0, res2);
            Assert.Equal(1, res3);
        }
    }
}
