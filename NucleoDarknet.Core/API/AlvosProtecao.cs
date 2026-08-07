namespace NucleoDarknet.Core.API
{
    /// <summary>
    /// Define quais tipos de símbolos uma proteção pode alvejar
    /// </summary>
    [System.Flags]
    public enum AlvosProtecao
    {
        /// <summary>Módulos (.NET assemblies)</summary>
        Modulos = 1,

        /// <summary>Classes/Structs</summary>
        Tipos = 2,

        /// <summary>Métodos/Funções</summary>
        Metodos = 4,

        /// <summary>Campos/Properties</summary>
        Campos = 8,

        /// <summary>Parâmetros de métodos</summary>
        Parametros = 16,

        /// <summary>Combinação: Tipos + Métodos</summary>
        TiposMetodos = Tipos | Metodos,

        /// <summary>Combinação: Métodos + Campos</summary>
        MetodosCampos = Metodos | Campos,

        /// <summary>Tudo</summary>
        Tudo = Modulos | Tipos | Metodos | Campos | Parametros
    }
}
