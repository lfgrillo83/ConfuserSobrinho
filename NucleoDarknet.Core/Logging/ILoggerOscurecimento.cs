namespace NucleoDarknet.Core.Logging
{
    /// <summary>
    /// Interface de logging para operações de oscurecimento
    /// </summary>
    public interface ILoggerOscurecimento
    {
        void Info(string mensagem);
        void Aviso(string mensagem);
        void Erro(string mensagem);
        void Debug(string mensagem);
    }
}
