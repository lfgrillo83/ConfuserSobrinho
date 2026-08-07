using System;
using System.Collections.Generic;

namespace NucleoDarknet.Core
{
    /// <summary>
    /// Registro central de serviços (Service Locator Pattern)
    /// Permite que proteções registrem e acessem serviços compartilhados
    /// </summary>
    public class RegistroServicos
    {
        private readonly Dictionary<Type, object> _servicos = new Dictionary<Type, object>();

        /// <summary>
        /// Registra um serviço
        /// </summary>
        public void RegistrarServico<TInterface>(TInterface implementacao) where TInterface : class
        {
            if (implementacao == null)
                throw new ArgumentNullException(nameof(implementacao));

            var tipoInterface = typeof(TInterface);
            if (_servicos.ContainsKey(tipoInterface))
            {
                _servicos[tipoInterface] = implementacao;
            }
            else
            {
                _servicos.Add(tipoInterface, implementacao);
            }
        }

        /// <summary>
        /// Obtém um serviço registrado
        /// </summary>
        public TInterface? ObterServico<TInterface>() where TInterface : class
        {
            var tipoInterface = typeof(TInterface);
            if (_servicos.TryGetValue(tipoInterface, out var servico))
            {
                return servico as TInterface;
            }

            return null;
        }

        /// <summary>
        /// Verifica se um serviço está registrado
        /// </summary>
        public bool TemServico<TInterface>() where TInterface : class
        {
            return _servicos.ContainsKey(typeof(TInterface));
        }

        /// <summary>
        /// Remove um serviço
        /// </summary>
        public void RemoverServico<TInterface>() where TInterface : class
        {
            _servicos.Remove(typeof(TInterface));
        }

        /// <summary>
        /// Limpa todos os serviços
        /// </summary>
        public void LimparServicos()
        {
            _servicos.Clear();
        }
    }
}
