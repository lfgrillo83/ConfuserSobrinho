namespace NucleoDarknet.Core.API
{
    /// <summary>
    /// Etapas do pipeline de execução
    /// As fases são inseridas em diferentes etapas
    /// </summary>
    public enum EtapaExecutacao
    {
        /// <summary>Fase de inspeção (uma vez)</summary>
        Inspeccao = 0,

        /// <summary>Antes do processamento de módulo</summary>
        PreProcessarModulo = 1,

        /// <summary>Processamento principal de módulo</summary>
        ProcessarModulo = 2,

        /// <summary>Otimização de métodos</summary>
        OtimizarMetodos = 3,

        /// <summary>Finalização de módulo</summary>
        FimModulo = 4,

        /// <summary>Escrita de módulo</summary>
        EscreverModulo = 5,

        /// <summary>Debug (PDB generation)</summary>
        Debug = 6,

        /// <summary>Packing</summary>
        Empacotar = 7,

        /// <summary>Salvar em disco</summary>
        Salvar = 8
    }
}
