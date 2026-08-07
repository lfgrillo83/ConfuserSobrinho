using System;
using System.Collections.Generic;
using dnlib.DotNet;

namespace NucleoDarknet.Core.API
{
    /// <summary>
    /// Parâmetros de execução de uma proteção
    /// Contém alvos e configurações
    /// </summary>
    public class ParametrosProtecao
    {
        /// <summary>
        /// Contexto de execução
        /// </summary>
        public ContextoExecucao? Contexto { get; set; }

        /// <summary>
        /// Alvos a processar (módulos, tipos, métodos, etc)
        /// </summary>
        public IEnumerable<object>? Alvos { get; set; }

        /// <summary>
        /// Dicionário de parâmetros customizados por proteção
        /// Exemplo: { "modo", "agressivo" }, { "nivel", 3 }
        /// </summary>
        private readonly Dictionary<string, object> _parametros;

        public ParametrosProtecao()
        {
            _parametros = new Dictionary<string, object>();
            Alvos = new List<object>();
        }

        /// <summary>
        /// Define um parâmetro
        /// </summary>
        public void DefinirParametro(string chave, object valor)
        {
            if (string.IsNullOrEmpty(chave))
                throw new ArgumentNullException(nameof(chave));

            _parametros[chave] = valor;
        }

        /// <summary>
        /// Obtém um parâmetro com valor padrão
        /// </summary>
        public T? ObterParametro<T>(string chave, T? valorPadrao = default)
        {
            if (string.IsNullOrEmpty(chave))
                return valorPadrao;

            if (_parametros.TryGetValue(chave, out var valor))
            {
                if (valor is T resultado)
                    return resultado;

                // Tentar converter
                try
                {
                    return (T)Convert.ChangeType(valor, typeof(T));
                }
                catch
                {
                    return valorPadrao;
                }
            }

            return valorPadrao;
        }

        /// <summary>
        /// Verifica se um parâmetro existe
        /// </summary>
        public bool TemParametro(string chave)
        {
            return _parametros.ContainsKey(chave);
        }

        /// <summary>
        /// Obtém todos os parâmetros
        /// </summary>
        public Dictionary<string, object> ObterTodos()
        {
            return new Dictionary<string, object>(_parametros);
        }
    }
}
