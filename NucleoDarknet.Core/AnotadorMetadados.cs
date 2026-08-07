using System;
using System.Collections.Generic;
using dnlib.DotNet;

namespace NucleoDarknet.Core
{
    /// <summary>
    /// Sistema de anotações para armazenar metadados sobre símbolos
    /// Permite que proteções compartilhem informações sobre classes, métodos, campos, etc
    /// </summary>
    public class AnotadorMetadados
    {
        // Dictionary que mapeia objeto DNLib -> dicionário de anotações
        private readonly Dictionary<object, Dictionary<string, object>> _anotacoes =
            new Dictionary<object, Dictionary<string, object>>();

        /// <summary>
        /// Adiciona uma anotação a um objeto
        /// </summary>
        public void Definir<T>(object alvo, string chave, T valor) where T : class
        {
            if (alvo == null)
                throw new ArgumentNullException(nameof(alvo));
            if (string.IsNullOrEmpty(chave))
                throw new ArgumentNullException(nameof(chave));

            if (!_anotacoes.TryGetValue(alvo, out var dict))
            {
                dict = new Dictionary<string, object>();
                _anotacoes[alvo] = dict;
            }

            dict[chave] = valor;
        }

        /// <summary>
        /// Obtém uma anotação de um objeto
        /// </summary>
        public T? Obter<T>(object alvo, string chave) where T : class
        {
            if (alvo == null)
                return null;
            if (string.IsNullOrEmpty(chave))
                return null;

            if (_anotacoes.TryGetValue(alvo, out var dict))
            {
                if (dict.TryGetValue(chave, out var valor))
                {
                    return valor as T;
                }
            }

            return null;
        }

        /// <summary>
        /// Verifica se um objeto tem uma anotação
        /// </summary>
        public bool Tem(object alvo, string chave)
        {
            if (alvo == null || string.IsNullOrEmpty(chave))
                return false;

            if (_anotacoes.TryGetValue(alvo, out var dict))
            {
                return dict.ContainsKey(chave);
            }

            return false;
        }

        /// <summary>
        /// Remove uma anotação
        /// </summary>
        public void Remover(object alvo, string chave)
        {
            if (alvo != null && _anotacoes.TryGetValue(alvo, out var dict))
            {
                dict.Remove(chave);
            }
        }

        /// <summary>
        /// Limpa todas as anotações de um objeto
        /// </summary>
        public void LimparObjeto(object alvo)
        {
            if (alvo != null)
            {
                _anotacoes.Remove(alvo);
            }
        }

        /// <summary>
        /// Limpa todas as anotações
        /// </summary>
        public void Limpar()
        {
            _anotacoes.Clear();
        }
    }
}
