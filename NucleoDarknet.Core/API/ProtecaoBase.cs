using System;
using System.Collections.Generic;

namespace NucleoDarknet.Core.API
{
    /// <summary>
    /// Classe base para todas as proteções
    /// Define a interface que cada proteção deve implementar
    /// </summary>
    public abstract class ProtecaoBase
    {
        /// <summary>
        /// Identificador único da proteção (ex: "ki.rename", "ki.controlflow")
        /// </summary>
        public abstract string Id { get; }

        /// <summary>
        /// Nome legível da proteção
        /// </summary>
        public abstract string Nome { get; }

        /// <summary>
        /// Descrição breve da proteção
        /// </summary>
        public abstract string Descricao { get; }

        /// <summary>
        /// Preset padrão desta proteção
        /// </summary>
        public virtual PresetProtecao Preset => PresetProtecao.Normal;

        /// <summary>
        /// Fases que esta proteção contribui
        /// </summary>
        private List<FaseProtecao> _fases = new List<FaseProtecao>();

        /// <summary>
        /// Obtém as fases desta proteção
        /// </summary>
        public IReadOnlyList<FaseProtecao> Fases => _fases.AsReadOnly();

        /// <summary>
        /// Chamado uma única vez quando a proteção é carregada
        /// Use para setup inicial
        /// </summary>
        protected virtual void InicializarProtecao(ContextoExecucao contexto)
        {
            // Override em subclasses se necessário
        }

        /// <summary>
        /// Popula o pipeline com fases
        /// </summary>
        protected abstract void PopularPipeline(PipelineProtecoes pipeline);

        /// <summary>
        /// Inicializa a proteção (chamado internamente)
        /// </summary>
        public void Inicializar(ContextoExecucao contexto)
        {
            if (contexto == null)
                throw new ArgumentNullException(nameof(contexto));

            contexto.Logger.Debug($"Inicializando proteção: {Nome} ({Id})");
            InicializarProtecao(contexto);
        }

        /// <summary>
        /// Popula o pipeline (chamado internamente)
        /// </summary>
        public void ConfigurarPipeline(PipelineProtecoes pipeline)
        {
            if (pipeline == null)
                throw new ArgumentNullException(nameof(pipeline));

            PopularPipeline(pipeline);
        }

        /// <summary>
        /// Registra uma fase
        /// </summary>
        protected void RegistrarFase(FaseProtecao fase)
        {
            if (fase != null && !_fases.Contains(fase))
            {
                _fases.Add(fase);
            }
        }

        public override string ToString()
        {
            return $"{Nome} ({Id})";
        }
    }
}
