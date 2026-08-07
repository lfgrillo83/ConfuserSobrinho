using System;

namespace NucleoDarknet.Core
{
    /// <summary>
    /// Exceção base para operações de oscurecimento
    /// </summary>
    public class ExcecaoOscurecimento : Exception
    {
        public ExcecaoOscurecimento(string mensagem) : base(mensagem)
        {
        }

        public ExcecaoOscurecimento(string mensagem, Exception inner)
            : base(mensagem, inner)
        {
        }
    }
}
