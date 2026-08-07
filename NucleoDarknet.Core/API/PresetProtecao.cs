namespace NucleoDarknet.Core.API
{
    /// <summary>
    /// Presets predefinidos de intensidade de proteção
    /// </summary>
    public enum PresetProtecao
    {
        /// <summary>Mínimo - Obfuscação leve, máxima performance</summary>
        Minimo = 0,

        /// <summary>Normal - Balanço entre obfuscação e performance</summary>
        Normal = 1,

        /// <summary>Agressivo - Máxima obfuscação, overhead aceitável</summary>
        Agressivo = 2
    }
}
