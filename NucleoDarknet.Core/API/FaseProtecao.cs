using System;

namespace NucleoDarknet.Core.API
{
    /// <summary>
    /// Representa uma fase de execução dentro do pipeline
    /// Cada proteção pode ter múltiplas fases em diferentes estágios
    /// </summary>
    public abstract class FaseProtecao
    {
        /// <summary>
        /// Proteção dona desta fase
        /// </summary>
        public ProtecaoBase Protecao { get; protected set; }

        /// <summary>
        /// Alvos que esta fase processa
        /// </summary>
        public abstract AlvosProtecao Alvos { get; }

        /// <summary>
        /// Nome legível da fase
        /// </summary>
        public abstract string Nome { get; }

        /// <summary>
        /// Estágio do pipeline em que esta fase executa
        /// </summary>
        public EtapaExecutacao Etapa { get; set; }

        public FaseProtecao(ProtecaoBase protecao)
        {
            Protecao = protecao ?? throw new ArgumentNullException(nameof(protecao));
        }

        /// <summary>
        /// Executa a fase
        /// </summary>
        public virtual void Executar(ContextoExecucao contexto, ParametrosProtecao parametros)
        {
            if (contexto == null)
                throw new ArgumentNullException(nameof(contexto));
            if (parametros == null)
                throw new ArgumentNullException(nameof(parametros));

            contexto.Logger.Debug($"Executando fase: {Nome} ({Protecao.Id})");
            ExecutarInterno(contexto, parametros);
        }

        /// <summary>
        /// Implementar em subclasses
        /// </summary>
        protected abstract void ExecutarInterno(ContextoExecucao contexto, ParametrosProtecao parametros);

        public override string ToString()
        {
            return $"{Nome} ({Protecao.Id})";
        }
    }
}
