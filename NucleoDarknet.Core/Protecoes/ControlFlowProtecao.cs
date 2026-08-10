using System;
using NucleoDarknet.Core.API;
using NucleoDarknet.Core.Logging;

namespace NucleoDarknet.Core.Protecoes
{
    /// <summary>
    /// Proteção de ofuscação de fluxo de controle
    /// Maneja switch statements, jumps, e adiciona predicados opacos
    /// </summary>
    public class ControlFlowProtecao : ProtecaoBase
    {
        /// <summary>
        /// Identificador único
        /// </summary>
        public override string Id => "ki.controlflow";

        /// <summary>
        /// Nome legível
        /// </summary>
        public override string Nome => "Control Flow Obfuscation";

        /// <summary>
        /// Descrição
        /// </summary>
        public override string Descricao =>
            "Ofusca o fluxo de controle convertendo switch/if em jumps indiretos, " +
            "adicionando predicados opacos e instruções de junk code";

        /// <summary>
        /// Preset: Agressivo (pode impactar performance)
        /// </summary>
        public override PresetProtecao Preset => PresetProtecao.Agressivo;

        /// <summary>
        /// Gerenciador de predicados opacos
        /// </summary>
        private PredicadoOpacoManager _predicados = null!;

        /// <summary>
        /// Enable/disable junk code injection
        /// </summary>
        private bool _injetarJunkCode = true;

        public void ConfigurarInjeccaoJunk(bool habilitar)
        {
            _injetarJunkCode = habilitar;
        }

        protected override void InicializarProtecao(ContextoExecucao contexto)
        {
            if (contexto == null)
                throw new ArgumentNullException(nameof(contexto));

            // Criar gerenciador de predicados opacos
            _predicados = new PredicadoOpacoManager();
            contexto.Logger.Debug($"ControlFlowProtecao inicializada");
            contexto.Logger.Debug($"  Junk code injection: {(_injetarJunkCode ? "ativada" : "desativada")}");

            // Registrar no contexto
            contexto.Registry.RegistrarServico<PredicadoOpacoManager>(_predicados);
        }

        protected override void PopularPipeline(PipelineProtecoes pipeline)
        {
            if (pipeline == null)
                throw new ArgumentNullException(nameof(pipeline));

            // Adicionar fases de controle flow
            var faseSwitchMangling = new FaseSwitchMangling(this, _predicados);
            var faseJunkCodeInjection = new FaseJunkCodeInjection(this, _predicados, _injetarJunkCode);
            var faseLoopUnrolling = new FaseLoopUnrolling(this);

            // Executar durante a otimização (após processamento básico)
            // Loop unrolling primeiro (antes de switch mangling para melhor performance)
            pipeline.InserirFase(EtapaExecutacao.OtimizarMetodos, faseLoopUnrolling);
            pipeline.InserirFase(EtapaExecutacao.OtimizarMetodos, faseSwitchMangling);
            pipeline.InserirFase(EtapaExecutacao.OtimizarMetodos, faseJunkCodeInjection);

            // Registrar fases
            RegistrarFase(faseLoopUnrolling);
            RegistrarFase(faseSwitchMangling);
            RegistrarFase(faseJunkCodeInjection);
        }

        /// <summary>
        /// Obtém o gerenciador de predicados
        /// </summary>
        public PredicadoOpacoManager ObterPredicados() => _predicados;
    }
}
