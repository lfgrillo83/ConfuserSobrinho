using System;
using NucleoDarknet.Core;
using NucleoDarknet.Core.Logging;
using Xunit;

namespace NucleoDarknet.Tests
{
    public class CoreTests
    {
        [Fact]
        public void ContextoExecucao_CriacaoPadrao_DeveFuncionar()
        {
            // Arrange & Act
            var contexto = new ContextoExecucao();

            // Assert
            Assert.NotNull(contexto);
            Assert.NotNull(contexto.Modulos);
            Assert.NotNull(contexto.Registry);
            Assert.NotNull(contexto.Anotacoes);
        }

        [Fact]
        public void RegistroServicos_RegistrarEObterServico_DeveFuncionar()
        {
            // Arrange
            var registro = new RegistroServicos();
            var servico = new LoggerConsole();

            // Act
            registro.RegistrarServico<ILoggerOscurecimento>(servico);
            var servicoObtido = registro.ObterServico<ILoggerOscurecimento>();

            // Assert
            Assert.NotNull(servicoObtido);
            Assert.Equal(servico, servicoObtido);
        }

        [Fact]
        public void RegistroServicos_TemServico_DeveRetornarCorreto()
        {
            // Arrange
            var registro = new RegistroServicos();
            var servico = new LoggerConsole();

            // Act
            registro.RegistrarServico<ILoggerOscurecimento>(servico);
            var tem = registro.TemServico<ILoggerOscurecimento>();

            // Assert
            Assert.True(tem);
            Assert.False(registro.TemServico<IDisposable>());
        }

        [Fact]
        public void AnotadorMetadados_DefinirEObter_DeveFuncionar()
        {
            // Arrange
            var anotador = new AnotadorMetadados();
            var alvo = new object();
            const string chave = "teste.chave";
            const string valor = "valor_teste";

            // Act
            anotador.Definir(alvo, chave, valor);
            var valorObtido = anotador.Obter<string>(alvo, chave);

            // Assert
            Assert.NotNull(valorObtido);
            Assert.Equal(valor, valorObtido);
        }

        [Fact]
        public void AnotadorMetadados_Tem_DeveRetornarCorreto()
        {
            // Arrange
            var anotador = new AnotadorMetadados();
            var alvo = new object();

            // Act
            var temAntes = anotador.Tem(alvo, "inexistente");
            anotador.Definir(alvo, "existente", "valor");
            var temDepois = anotador.Tem(alvo, "existente");

            // Assert
            Assert.False(temAntes);
            Assert.True(temDepois);
        }

        [Fact]
        public void ParametrosMotor_Criacao_DeveTerValoresPadrao()
        {
            // Arrange & Act
            var parametros = new ParametrosMotor();

            // Assert
            Assert.NotNull(parametros.Logger);
            Assert.NotNull(parametros.DiretorioBase);
            Assert.NotNull(parametros.DiretorioSaida);
            Assert.False(parametros.IniciadoPorPacker);
        }

        [Fact]
        public void LoggerConsole_InfoAviso_NaoDeveInicarExcecao()
        {
            // Arrange
            var logger = new LoggerConsole();

            // Act & Assert
            logger.Info("Mensagem de info");
            logger.Aviso("Mensagem de aviso");
            logger.Erro("Mensagem de erro");
            logger.Debug("Mensagem de debug");
        }

        [Fact]
        public void ContextoExecucao_VerificarCancelamento_NaoDeveLancarQuandoNaoCancel()
        {
            // Arrange
            var contexto = new ContextoExecucao();

            // Act & Assert - não deve lançar
            contexto.VerificarCancelamento();
        }
    }
}
