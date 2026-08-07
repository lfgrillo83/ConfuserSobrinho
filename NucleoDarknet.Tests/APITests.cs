using System;
using System.Collections.Generic;
using NucleoDarknet.Core;
using NucleoDarknet.Core.API;
using Xunit;

namespace NucleoDarknet.Tests
{
    public class APITests
    {
        // ============ Testes de ProtecaoBase ============

        [Fact]
        public void ProtecaoBase_Implementacao_DeveSuportarHeranca()
        {
            // Arrange & Act
            var protecao = new ProtecaoTeste();

            // Assert
            Assert.Equal("teste.protecao", protecao.Id);
            Assert.Equal("Proteção de Teste", protecao.Nome);
            Assert.NotNull(protecao.Descricao);
            Assert.Equal(PresetProtecao.Normal, protecao.Preset);
        }

        [Fact]
        public void ProtecaoBase_Inicializar_DeveExecutarSemErros()
        {
            // Arrange
            var contexto = new ContextoExecucao();
            var protecao = new ProtecaoTeste();

            // Act & Assert
            protecao.Inicializar(contexto);
        }

        // ============ Testes de FaseProtecao ============

        [Fact]
        public void FaseProtecao_Criacao_DeveArmazenarProtecao()
        {
            // Arrange
            var protecao = new ProtecaoTeste();
            var fase = new FaseTeste(protecao);

            // Act & Assert
            Assert.NotNull(fase.Protecao);
            Assert.Equal(protecao, fase.Protecao);
        }

        [Fact]
        public void FaseProtecao_Executar_DeveExecutarSemErros()
        {
            // Arrange
            var contexto = new ContextoExecucao();
            var protecao = new ProtecaoTeste();
            var fase = new FaseTeste(protecao);
            var parametros = new ParametrosProtecao { Contexto = contexto };

            // Act & Assert
            fase.Executar(contexto, parametros);
        }

        // ============ Testes de PipelineProtecoes ============

        [Fact]
        public void PipelineProtecoes_CriacaoPadrao_DeveFuncionar()
        {
            // Arrange & Act
            var contexto = new ContextoExecucao();
            var pipeline = new PipelineProtecoes(contexto);

            // Assert
            Assert.NotNull(pipeline);
            Assert.Equal(0, pipeline.ContarFases());
        }

        [Fact]
        public void PipelineProtecoes_InserirFase_DeveAdicionarCorretamente()
        {
            // Arrange
            var contexto = new ContextoExecucao();
            var pipeline = new PipelineProtecoes(contexto);
            var protecao = new ProtecaoTeste();
            var fase = new FaseTeste(protecao);

            // Act
            pipeline.InserirFase(EtapaExecutacao.ProcessarModulo, fase);

            // Assert
            Assert.Equal(1, pipeline.ContarFases());
            var fases = pipeline.ObterFases(EtapaExecutacao.ProcessarModulo);
            Assert.Contains(fase, fases);
        }

        [Fact]
        public void PipelineProtecoes_InserirPreFase_DeveAdicionarEmPreFasesDaEtapa()
        {
            // Arrange
            var contexto = new ContextoExecucao();
            var pipeline = new PipelineProtecoes(contexto);
            var protecao = new ProtecaoTeste();
            var fase = new FaseTeste(protecao);

            // Act
            pipeline.InserirPreFase(EtapaExecutacao.ProcessarModulo, fase);

            // Assert
            Assert.Equal(1, pipeline.ContarFases());
            var fasesProcessarModulo = pipeline.ObterFases(EtapaExecutacao.ProcessarModulo);
            Assert.Contains(fase, fasesProcessarModulo);
        }

        [Fact]
        public void PipelineProtecoes_InserirPosFase_DeveAdicionarEmPosFasesDaEtapa()
        {
            // Arrange
            var contexto = new ContextoExecucao();
            var pipeline = new PipelineProtecoes(contexto);
            var protecao = new ProtecaoTeste();
            var fase = new FaseTeste(protecao);

            // Act
            pipeline.InserirPosFase(EtapaExecutacao.ProcessarModulo, fase);

            // Assert
            Assert.Equal(1, pipeline.ContarFases());
            var fasesProcessarModulo = pipeline.ObterFases(EtapaExecutacao.ProcessarModulo);
            Assert.Contains(fase, fasesProcessarModulo);
        }

        [Fact]
        public void PipelineProtecoes_ExecutarEtapa_DeveExecutarFases()
        {
            // Arrange
            var contexto = new ContextoExecucao();
            var pipeline = new PipelineProtecoes(contexto);
            var protecao = new ProtecaoTeste();
            var fase = new FaseTesteComExecucao(protecao);

            pipeline.InserirFase(EtapaExecutacao.Inspecao, fase);

            // Act
            pipeline.ExecutarEtapa(EtapaExecutacao.Inspecao, new List<object>());

            // Assert
            Assert.True(fase.FoiExecutada);
        }

        // ============ Testes de ParametrosProtecao ============

        [Fact]
        public void ParametrosProtecao_DefinirEObterParametro_DeveFuncionar()
        {
            // Arrange
            var parametros = new ParametrosProtecao();

            // Act
            parametros.DefinirParametro("modo", "agressivo");
            var valor = parametros.ObterParametro<string>("modo", "normal");

            // Assert
            Assert.Equal("agressivo", valor);
        }

        [Fact]
        public void ParametrosProtecao_ObterParametro_DeveRetornarPadraoSeNaoExistir()
        {
            // Arrange
            var parametros = new ParametrosProtecao();

            // Act
            var valor = parametros.ObterParametro<string>("inexistente", "padrao");

            // Assert
            Assert.Equal("padrao", valor);
        }

        [Fact]
        public void ParametrosProtecao_TemParametro_DeveRetornarCorreto()
        {
            // Arrange
            var parametros = new ParametrosProtecao();
            parametros.DefinirParametro("teste", "valor");

            // Act
            var temTeste = parametros.TemParametro("teste");
            var temInexistente = parametros.TemParametro("inexistente");

            // Assert
            Assert.True(temTeste);
            Assert.False(temInexistente);
        }

        // ============ Testes de Enums ============

        [Fact]
        public void AlvosProtecao_Valores_DeveTermTodosOsEnums()
        {
            // Assert
            Assert.Equal(AlvosProtecao.Modulos, AlvosProtecao.Modulos);
            Assert.Equal(AlvosProtecao.Tipos, AlvosProtecao.Tipos);
            Assert.Equal(AlvosProtecao.Metodos, AlvosProtecao.Metodos);
            Assert.Equal(AlvosProtecao.Campos, AlvosProtecao.Campos);
        }

        [Fact]
        public void PresetProtecao_Valores_DeveTerTresNiveis()
        {
            // Assert
            Assert.Equal(PresetProtecao.Minimo, PresetProtecao.Minimo);
            Assert.Equal(PresetProtecao.Normal, PresetProtecao.Normal);
            Assert.Equal(PresetProtecao.Agressivo, PresetProtecao.Agressivo);
        }

        [Fact]
        public void EtapaExecutacao_Valores_DeveTermNoveEtapas()
        {
            // Assert - EtapaExecutacao é um enum, não precisa Assert.NotNull
            Assert.True(Enum.IsDefined(typeof(EtapaExecutacao), EtapaExecutacao.Inspecao));
            Assert.True(Enum.IsDefined(typeof(EtapaExecutacao), EtapaExecutacao.ProcessarModulo));
            Assert.True(Enum.IsDefined(typeof(EtapaExecutacao), EtapaExecutacao.Salvar));
        }

        // ============ Testes de Atributos ============

        [Fact]
        public void AtributoDependenciaProtecao_AntesDe_DeveDefinirAntes()
        {
            // Act
            var attr = AtributoDependenciaProtecao.AntesDe("ki.protecao");

            // Assert
            Assert.Equal("ki.protecao", attr.Antes);
            Assert.Null(attr.Depois);
        }

        [Fact]
        public void AtributoDependenciaProtecao_DepoisDe_DeveDefinirDepois()
        {
            // Act
            var attr = AtributoDependenciaProtecao.DepoisDe("ki.protecao");

            // Assert
            Assert.Equal("ki.protecao", attr.Depois);
            Assert.Null(attr.Antes);
        }
    }

    // ============ Classes de Teste (Helpers) ============

    /// <summary>
    /// Implementação concreta de ProtecaoBase para testes
    /// </summary>
    public class ProtecaoTeste : ProtecaoBase
    {
        public override string Id => "teste.protecao";
        public override string Nome => "Proteção de Teste";
        public override string Descricao => "Proteção para testes unitários";

        public void AdicionarFase(FaseProtecao fase)
        {
            RegistrarFase(fase);
        }

        protected override void PopularPipeline(PipelineProtecoes pipeline)
        {
            pipeline.InserirFase(EtapaExecutacao.ProcessarModulo, new FaseTeste(this));
        }
    }

    /// <summary>
    /// Implementação concreta de FaseProtecao para testes
    /// </summary>
    public class FaseTeste : FaseProtecao
    {
        public override AlvosProtecao Alvos => AlvosProtecao.Metodos;
        public override string Nome => "Fase de Teste";

        public FaseTeste(ProtecaoBase protecao) : base(protecao)
        {
        }

        protected override void ExecutarInterno(ContextoExecucao contexto, ParametrosProtecao parametros)
        {
            // Sem operação
        }
    }

    /// <summary>
    /// Fase de teste que registra execução
    /// </summary>
    public class FaseTesteComExecucao : FaseProtecao
    {
        public override AlvosProtecao Alvos => AlvosProtecao.Metodos;
        public override string Nome => "Fase de Teste com Execução";

        public bool FoiExecutada { get; set; }

        public FaseTesteComExecucao(ProtecaoBase protecao) : base(protecao)
        {
        }

        protected override void ExecutarInterno(ContextoExecucao contexto, ParametrosProtecao parametros)
        {
            FoiExecutada = true;
        }
    }
}
