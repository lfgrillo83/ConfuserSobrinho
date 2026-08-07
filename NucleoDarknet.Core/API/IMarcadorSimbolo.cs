using dnlib.DotNet;

namespace NucleoDarknet.Core.API
{
    /// <summary>
    /// Interface para sistema de marcação de símbolos
    /// Marcas indicam quais símbolos devem ser processados por proteções
    /// </summary>
    public interface IMarcadorSimbolo
    {
        /// <summary>
        /// Marca um símbolo para processamento
        /// </summary>
        void Marcar(object simbolo, string chave, object valor);

        /// <summary>
        /// Desmarca um símbolo
        /// </summary>
        void Desmarcar(object simbolo, string chave);

        /// <summary>
        /// Verifica se um símbolo está marcado
        /// </summary>
        bool EstaMarcado(object simbolo, string chave);

        /// <summary>
        /// Obtém valor da marcação
        /// </summary>
        T ObterMarca<T>(object simbolo, string chave) where T : class;
    }
}
