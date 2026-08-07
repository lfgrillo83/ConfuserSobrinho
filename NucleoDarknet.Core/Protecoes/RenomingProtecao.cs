using System;
using NucleoDarknet.Core.API;
using NucleoDarknet.Core.Logging;

namespace NucleoDarknet.Core.Protecoes
{
    /// <summary>
    /// Proteção de renaming: ofusca nomes de tipos, métodos, campos
    /// Renderiza os símbolos ilegíveis mantendo a funcionalidade do código
    /// </summary>
    public class RenomingProtecao : ProtecaoBase
    {
        /// <summary>
        /// Identificador único desta proteção
        /// </summary>
        public override string Id => "ki.rename";

        /// <summary>
        /// Nome legível
        /// </summary>
        public override string Nome => "Renaming (Ofuscação de Identificadores)";

        /// <summary>
        /// Descrição detalhada
        /// </summary>
        public override string Descricao =>
            "Renomeia tipos, métodos e campos para nomes aleatórios, " +
            "tornando o código ilegível sem alterar a funcionalidade";

        /// <summary>
        /// Preset padrão (agressivo, pois é rápido)
        /// </summary>
        public override PresetProtecao Preset => PresetProtecao.Agressivo;

        /// <summary>
        /// Tabela de mapeamento de renominações
        /// </summary>
        private TabelaRenaming _tabela = null!;

        /// <summary>
        /// Estilo de geração de nomes
        /// </summary>
        private GeradorNomesAleatorios.NomeEstilo _estilo = GeradorNomesAleatorios.NomeEstilo.ASCII;

        /// <summary>
        /// Setter para configurar o estilo de geração
        /// </summary>
        public void ConfigurarEstilo(GeradorNomesAleatorios.NomeEstilo estilo)
        {
            _estilo = estilo;
        }

        protected override void InicializarProtecao(ContextoExecucao contexto)
        {
            if (contexto == null)
                throw new ArgumentNullException(nameof(contexto));

            // Criar tabela de renaming
            _tabela = new TabelaRenaming(_estilo);
            contexto.Logger.Debug($"RenomingProtecao inicializada com estilo: {_estilo}");

            // Registrar tabela no contexto para acesso de outras fases
            contexto.Registry.RegistrarServico<TabelaRenaming>(_tabela);
        }

        protected override void PopularPipeline(PipelineProtecoes pipeline)
        {
            if (pipeline == null)
                throw new ArgumentNullException(nameof(pipeline));

            // Adicionar fases de renaming em sequência
            // Tipicamente: tipos antes de métodos, métodos antes de campos
            var fasesTipos = new FaseRenamingTipos(this, _tabela);
            var fasesMetodos = new FaseRenamingMetodos(this, _tabela);
            var fasesCampos = new FaseRenamingCampos(this, _tabela);

            // Registrar fases no pipeline
            // ProcessarModulo é onde a maioria das proteções operam
            pipeline.InserirFase(EtapaExecutacao.ProcessarModulo, fasesTipos);
            pipeline.InserirFase(EtapaExecutacao.ProcessarModulo, fasesMetodos);
            pipeline.InserirFase(EtapaExecutacao.ProcessarModulo, fasesCampos);

            // Registrar para rastreamento
            RegistrarFase(fasesTipos);
            RegistrarFase(fasesMetodos);
            RegistrarFase(fasesCampos);
        }

        /// <summary>
        /// Obtém a tabela de renaming (para testes/debug)
        /// </summary>
        public TabelaRenaming ObterTabela() => _tabela;

        /// <summary>
        /// Exporta o mapeamento de renaming para análise
        /// </summary>
        public void ExportarMapeamento(ILoggerOscurecimento logger)
        {
            if (logger == null)
                throw new ArgumentNullException(nameof(logger));

            logger.Info("=== MAPEAMENTO DE RENAMING ===");
            logger.Info($"Total de símbolos renomeados: {_tabela.ContarRenomacoes()}");

            foreach (var entrada in _tabela.ObterTodas())
            {
                logger.Info($"[{entrada.TipoSimbolo}] {entrada.SymbolOriginal} → {entrada.NovoNome} (chave: {entrada.Chave})");
            }
            logger.Info("============================");
        }
    }
}
