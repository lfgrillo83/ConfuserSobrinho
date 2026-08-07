using System;

namespace NucleoDarknet.Core.API
{
    /// <summary>
    /// Atributo para especificar dependências entre proteções
    /// Permite ordenação automática via topologic sort
    /// </summary>
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = true)]
    public class AtributoDependenciaProtecao : Attribute
    {
        /// <summary>
        /// ID da proteção que deve executar ANTES desta
        /// </summary>
        public string? Antes { get; set; }

        /// <summary>
        /// ID da proteção que deve executar DEPOIS desta
        /// </summary>
        public string? Depois { get; set; }

        /// <summary>
        /// Criar dependência: esta proteção executa ANTES do ID especificado
        /// </summary>
        public static AtributoDependenciaProtecao AntesDe(string protecaoId)
        {
            return new AtributoDependenciaProtecao { Antes = protecaoId };
        }

        /// <summary>
        /// Criar dependência: esta proteção executa DEPOIS do ID especificado
        /// </summary>
        public static AtributoDependenciaProtecao DepoisDe(string protecaoId)
        {
            return new AtributoDependenciaProtecao { Depois = protecaoId };
        }
    }
}
