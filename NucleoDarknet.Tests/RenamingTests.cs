using System;
using System.Collections.Generic;
using NucleoDarknet.Core;
using NucleoDarknet.Core.API;
using NucleoDarknet.Core.Protecoes;
using Xunit;

namespace NucleoDarknet.Tests
{
    public class RenamingTests
    {
        // ============ Testes de GeradorNomesAleatorios ============

        [Fact]
        public void GeradorNomesAleatorios_GerarASCII_DeveRetornarNomeValido()
        {
            // Arrange
            var gerador = new GeradorNomesAleatorios(GeradorNomesAleatorios.NomeEstilo.ASCII);

            // Act
            var nome = gerador.Gerar(8);

            // Assert
            Assert.NotNull(nome);
            Assert.Equal(8, nome.Length);
            Assert.Matches(@"^[a-zA-Z]{8}$", nome);
        }

        [Fact]
        public void GeradorNomesAleatorios_GerarUnicode_DeveRetornarNomeValido()
        {
            // Arrange
            var gerador = new GeradorNomesAleatorios(GeradorNomesAleatorios.NomeEstilo.Unicode);

            // Act
            var nome = gerador.Gerar(8);

            // Assert
            Assert.NotNull(nome);
            Assert.Equal(8, nome.Length);
        }

        [Fact]
        public void GeradorNomesAleatorios_GerarCJK_DeveRetornarNomeValido()
        {
            // Arrange
            var gerador = new GeradorNomesAleatorios(GeradorNomesAleatorios.NomeEstilo.CJK);

            // Act
            var nome = gerador.Gerar(4);

            // Assert
            Assert.NotNull(nome);
            Assert.Equal(4, nome.Length);
        }

        [Fact]
        public void GeradorNomesAleatorios_ComSemeSame_DeveGerarNomesDiferentes()
        {
            // Arrange
            var gerador1 = new GeradorNomesAleatorios(GeradorNomesAleatorios.NomeEstilo.ASCII, 42);
            var gerador2 = new GeradorNomesAleatorios(GeradorNomesAleatorios.NomeEstilo.ASCII, 42);
            var gerador3 = new GeradorNomesAleatorios(GeradorNomesAleatorios.NomeEstilo.ASCII, 99);

            // Act
            var nome1a = gerador1.Gerar(8);
            var nome1b = gerador1.Gerar(8);
            var nome2 = gerador2.Gerar(8);
            var nome3 = gerador3.Gerar(8);

            // Assert
            // Mesma semente deve gerar mesmo primeiro nome
            Assert.Equal(nome1a, nome2);
            // Nomes subsequentes devem ser diferentes
            Assert.NotEqual(nome1a, nome1b);
            // Sementes diferentes devem gerar nomes diferentes (alta probabilidade)
            Assert.NotEqual(nome1a, nome3);
        }

        [Fact]
        public void GeradorNomesAleatorios_GerarComComprimentoInvalido_DeveLancarExcecao()
        {
            // Arrange
            var gerador = new GeradorNomesAleatorios();

            // Act & Assert
            Assert.Throws<ArgumentOutOfRangeException>(() => gerador.Gerar(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => gerador.Gerar(-1));
        }

        [Fact]
        public void GeradorNomesAleatorios_GerarChaveReversivel_DeveRetornarValorConsistente()
        {
            // Arrange
            string nome = "TestName123";

            // Act
            int chave1 = GeradorNomesAleatorios.GerarChaveReversivelPara(nome);
            int chave2 = GeradorNomesAleatorios.GerarChaveReversivelPara(nome);

            // Assert
            Assert.Equal(chave1, chave2);
            Assert.True(chave1 >= 0);
        }

        // ============ Testes de TabelaRenaming ============

        [Fact]
        public void TabelaRenaming_Registrar_DeveArmazenarMapeamento()
        {
            // Arrange
            var tabela = new TabelaRenaming();
            object simbolo = new object();

            // Act
            tabela.Registrar(simbolo, "OriginalName", "NovoNome123", "Type");

            // Assert
            Assert.True(tabela.EstahRenomeado(simbolo));
            Assert.Equal("NovoNome123", tabela.ObterNovoNome(simbolo));
        }

        [Fact]
        public void TabelaRenaming_GerarERegistrar_DeveRetornarNovoNome()
        {
            // Arrange
            var tabela = new TabelaRenaming();
            object simbolo = new object();

            // Act
            string novoNome = tabela.GerarERegistrar(simbolo, "Original", "Type");

            // Assert
            Assert.NotNull(novoNome);
            Assert.True(tabela.EstahRenomeado(simbolo));
            Assert.Equal(novoNome, tabela.ObterNovoNome(simbolo));
        }

        [Fact]
        public void TabelaRenaming_GerarERegistrarMultiplasChamadas_DeveRetornarMesmoNome()
        {
            // Arrange
            var tabela = new TabelaRenaming();
            object simbolo = new object();

            // Act
            string nome1 = tabela.GerarERegistrar(simbolo, "Original", "Type");
            string nome2 = tabela.GerarERegistrar(simbolo, "Original", "Type");

            // Assert
            Assert.Equal(nome1, nome2);
        }

        [Fact]
        public void TabelaRenaming_ContarRenomacoes_DeveRetornarQuantidadeCorreta()
        {
            // Arrange
            var tabela = new TabelaRenaming();

            // Act
            tabela.Registrar(new object(), "Original1", "Novo1", "Type");
            tabela.Registrar(new object(), "Original2", "Novo2", "Method");
            tabela.Registrar(new object(), "Original3", "Novo3", "Field");

            // Assert
            Assert.Equal(3, tabela.ContarRenomacoes());
        }

        [Fact]
        public void TabelaRenaming_Limpar_DeveZerarContador()
        {
            // Arrange
            var tabela = new TabelaRenaming();
            tabela.Registrar(new object(), "Orig", "Novo", "Type");
            Assert.Equal(1, tabela.ContarRenomacoes());

            // Act
            tabela.Limpar();

            // Assert
            Assert.Equal(0, tabela.ContarRenomacoes());
        }

        [Fact]
        public void TabelaRenaming_ObterTodasRenomacoes_DeveRetornarListaCompleta()
        {
            // Arrange
            var tabela = new TabelaRenaming();
            tabela.Registrar(new object(), "Orig1", "Novo1", "Type");
            tabela.Registrar(new object(), "Orig2", "Novo2", "Method");

            // Act
            var todas = tabela.ObterTodas();

            // Assert
            Assert.NotNull(todas);
            var lista = new List<TabelaRenaming.EntradaRenaming>(todas);
            Assert.Equal(2, lista.Count);
        }

        // ============ Testes de RenomingProtecao ============

        [Fact]
        public void RenomingProtecao_Propriedades_DeveTermValoresCertos()
        {
            // Arrange & Act
            var protecao = new RenomingProtecao();

            // Assert
            Assert.Equal("ki.rename", protecao.Id);
            Assert.NotNull(protecao.Nome);
            Assert.NotNull(protecao.Descricao);
            Assert.Equal(PresetProtecao.Agressivo, protecao.Preset);
        }

        [Fact]
        public void RenomingProtecao_Inicializar_DevePopularTabela()
        {
            // Arrange
            var protecao = new RenomingProtecao();
            var contexto = new ContextoExecucao();

            // Act
            protecao.Inicializar(contexto);

            // Assert
            var tabela = protecao.ObterTabela();
            Assert.NotNull(tabela);
        }

        [Fact]
        public void RenomingProtecao_ConfigurarPipeline_DeveAdicionarFases()
        {
            // Arrange
            var protecao = new RenomingProtecao();
            var contexto = new ContextoExecucao();
            var pipeline = new PipelineProtecoes(contexto);

            // Act
            protecao.Inicializar(contexto);
            protecao.ConfigurarPipeline(pipeline);

            // Assert
            var fases = pipeline.ObterFases(EtapaExecutacao.ProcessarModulo);
            Assert.NotEmpty(fases);
            // Deve ter 3 fases: tipos, métodos, campos
            Assert.True(fases.Count >= 3);
        }

        [Fact]
        public void RenomingProtecao_ConfigurarEstilo_DeveAceitar()
        {
            // Arrange
            var protecao = new RenomingProtecao();

            // Act & Assert
            protecao.ConfigurarEstilo(GeradorNomesAleatorios.NomeEstilo.Unicode);
            protecao.ConfigurarEstilo(GeradorNomesAleatorios.NomeEstilo.CJK);
            protecao.ConfigurarEstilo(GeradorNomesAleatorios.NomeEstilo.Confusionista);
        }

        [Fact]
        public void RenomingProtecao_ExportarMapeamento_DeveExecutarSemErros()
        {
            // Arrange
            var protecao = new RenomingProtecao();
            var contexto = new ContextoExecucao();
            var logger = contexto.Logger;

            // Act
            protecao.Inicializar(contexto);
            var tabela = protecao.ObterTabela();
            tabela.Registrar(new object(), "Original", "Novo", "Type");

            // Assert - não deve lançar exceção
            protecao.ExportarMapeamento(logger);
        }

        // ============ Testes de Integração ============

        [Fact]
        public void RenomingProtecao_IntegracaoPipeline_DeveExecutarFases()
        {
            // Arrange
            var protecao = new RenomingProtecao();
            var contexto = new ContextoExecucao();
            var pipeline = new PipelineProtecoes(contexto);

            // Act
            protecao.Inicializar(contexto);
            protecao.ConfigurarPipeline(pipeline);

            // Simular alvos dummy
            var alvos = new List<object> { new object(), new object() };
            var parametros = new ParametrosProtecao { Contexto = contexto, Alvos = alvos };

            // Assert - não deve lançar exceção
            pipeline.ExecutarEtapa(EtapaExecutacao.ProcessarModulo, alvos);
        }
    }
}
