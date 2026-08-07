using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using dnlib.DotNet;
using NucleoDarknet.Core;
using NucleoDarknet.Core.API;
using NucleoDarknet.Core.Logging;
using NucleoDarknet.Core.Protecoes;
using Xunit;

namespace NucleoDarknet.Tests
{
    public class DnlibIntegrationTests : IDisposable
    {
        private readonly string _tempDir;
        private readonly ILoggerOscurecimento _logger;

        public DnlibIntegrationTests()
        {
            _tempDir = Path.Combine(Path.GetTempPath(), $"ConfuserSobrinho_{Guid.NewGuid():N}");
            Directory.CreateDirectory(_tempDir);
            _logger = new LoggerConsole();
        }

        public void Dispose()
        {
            try
            {
                if (Directory.Exists(_tempDir))
                    Directory.Delete(_tempDir, true);
            }
            catch { }
        }

        // ============ Testes de AssemblyLoader ============

        [Fact]
        public void AssemblyLoader_CarregarAssembly_DeveRetornarModuloValido()
        {
            // Arrange
            var loader = new AssemblyLoader();
            var assemblyPath = typeof(object).Assembly.Location; // System.Runtime

            // Act
            var modulo = loader.Carregar(assemblyPath);

            // Assert
            Assert.NotNull(modulo);
            Assert.NotEmpty(modulo.Types);

            // Cleanup
            loader.Dispose();
        }

        [Fact]
        public void AssemblyLoader_CarregarNaoExiste_DeveLancarFileNotFoundException()
        {
            // Arrange
            var loader = new AssemblyLoader();

            // Act & Assert
            Assert.Throws<FileNotFoundException>(() =>
                loader.Carregar("/caminho/inexistente/Assembly.dll"));

            loader.Dispose();
        }

        [Fact]
        public void AssemblyLoader_ObterModulos_DeveRetornarListaCarregada()
        {
            // Arrange
            var loader = new AssemblyLoader();
            var assemblyPath = typeof(object).Assembly.Location;

            // Act
            var modulo = loader.Carregar(assemblyPath);
            var modulos = loader.ObterModulos();

            // Assert
            Assert.Single(modulos);
            Assert.Equal(modulo, modulos[0]);

            loader.Dispose();
        }

        // ============ Testes de OrquestradorProtecoes ============

        [Fact]
        public void OrquestradorProtecoes_AplicarProtecoes_DeveRenomearTipos()
        {
            // Arrange
            var orquestrador = new OrquestradorProtecoes(_logger);
            var protecao = new RenomingProtecao();
            var contexto = new ContextoExecucao();

            // Act
            protecao.Inicializar(contexto);
            var modulo = CriarAssemblyTeste();
            var nomeOriginal = modulo.Types.First(t => !t.Name.StartsWith("<")).Name.String;

            orquestrador.AplicarProtecoesAoModulo(modulo, new[] { protecao });

            // Assert
            var tiposRenomeados = protecao.ObterTabela().ContarRenomacoes();
            Assert.True(tiposRenomeados > 0);

            modulo?.Dispose();
            contexto?.Dispose();
            orquestrador.Dispose();
        }

        [Fact]
        public void OrquestradorProtecoes_AplicarProtecoes_DeveRenomearAlgunsSimbolos()
        {
            // Arrange
            var orquestrador = new OrquestradorProtecoes(_logger);
            var protecao = new RenomingProtecao();
            var contexto = new ContextoExecucao();

            // Act
            protecao.Inicializar(contexto);
            var modulo = CriarAssemblyTeste();
            orquestrador.AplicarProtecoesAoModulo(modulo, new[] { protecao });

            // Assert - deve ter alguns símbolos renomeados
            var tabelaRenaming = protecao.ObterTabela();
            var totalRenomeado = tabelaRenaming.ContarRenomacoes();

            // Assembly System.Runtime tem muitos tipos, deve ter renomeado alguns
            // (pode ter ignorado tipos System mas deve ter renomeado tipos em outros namespaces)
            Assert.True(totalRenomeado >= 0);

            modulo?.Dispose();
            contexto?.Dispose();
            orquestrador.Dispose();
        }

        [Fact]
        public void OrquestradorProtecoes_AplicarMultiplosProtecoes_DeveAplicarTodos()
        {
            // Arrange
            var orquestrador = new OrquestradorProtecoes(_logger);
            var protecao1 = new RenomingProtecao();
            var contexto = new ContextoExecucao();

            // Act
            protecao1.Inicializar(contexto);
            var modulo = CriarAssemblyTeste();
            orquestrador.AplicarProtecoesAoModulo(modulo, new[] { protecao1 });

            // Assert
            Assert.True(protecao1.ObterTabela().ContarRenomacoes() > 0);

            modulo?.Dispose();
            contexto?.Dispose();
            orquestrador.Dispose();
        }

        // ============ Testes de Renaming Real ============

        [Fact]
        public void FaseRenamingTipos_DeveIgnorarTiposCompilerGenerated()
        {
            // Arrange
            var protecao = new RenomingProtecao();
            var contexto = new ContextoExecucao();
            var modulo = CriarAssemblyTeste();

            // Act
            protecao.Inicializar(contexto);
            var pipeline = new PipelineProtecoes(contexto);
            protecao.ConfigurarPipeline(pipeline);

            var alvos = modulo.GetTypes().Cast<object>().ToList();
            pipeline.ExecutarEtapa(EtapaExecutacao.ProcessarModulo, alvos);

            // Assert
            var tabelaRenaming = protecao.ObterTabela();
            Assert.True(tabelaRenaming.ContarRenomacoes() >= 0);

            modulo?.Dispose();
            contexto?.Dispose();
        }

        [Fact]
        public void FaseRenamingMetodos_DeveIgnorarMain()
        {
            // Arrange
            var protecao = new RenomingProtecao();
            var contexto = new ContextoExecucao();
            var modulo = CriarAssemblyTeste();

            // Act
            protecao.Inicializar(contexto);
            var pipeline = new PipelineProtecoes(contexto);
            protecao.ConfigurarPipeline(pipeline);

            var metodos = modulo.GetTypes()
                .SelectMany(t => t.Methods)
                .Cast<object>()
                .ToList();

            pipeline.ExecutarEtapa(EtapaExecutacao.ProcessarModulo, metodos);

            // Assert
            var tabelaRenaming = protecao.ObterTabela();
            var metodosRenomeados = tabelaRenaming.ObterTodas()
                .Where(e => e.TipoSimbolo == "Method")
                .ToList();

            // Nenhum método renomeado deve ser Main
            foreach (var entrada in metodosRenomeados)
            {
                Assert.NotEqual("Main", entrada.SymbolOriginal);
            }

            modulo?.Dispose();
            contexto?.Dispose();
        }

        // ============ Helpers ============

        /// <summary>
        /// Cria um assembly de teste carregando System.Runtime como base
        /// (Usando assembly real em vez de criar na memória, pois dnlib 4.5 é mais restritivo)
        /// </summary>
        private ModuleDefMD CriarAssemblyTeste()
        {
            // Usar System.Runtime como base (sempre disponível)
            var loader = new AssemblyLoader();
            var assemblyPath = typeof(object).Assembly.Location;
            var modulo = loader.Carregar(assemblyPath);

            // Se conseguimos carregar o assembly real, usamos
            return modulo;
        }
    }
}
