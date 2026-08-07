using System;

namespace NucleoDarknet.Core.Logging
{
    /// <summary>
    /// Implementação de logger que escreve no console
    /// </summary>
    public class LoggerConsole : ILoggerOscurecimento
    {
        public void Info(string mensagem)
        {
            Console.WriteLine($"[INFO] {DateTime.Now:HH:mm:ss} - {mensagem}");
        }

        public void Aviso(string mensagem)
        {
            var corAnterior = Console.ForegroundColor;
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine($"[AVISO] {DateTime.Now:HH:mm:ss} - {mensagem}");
            Console.ForegroundColor = corAnterior;
        }

        public void Erro(string mensagem)
        {
            var corAnterior = Console.ForegroundColor;
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine($"[ERRO] {DateTime.Now:HH:mm:ss} - {mensagem}");
            Console.ForegroundColor = corAnterior;
        }

        public void Debug(string mensagem)
        {
            var corAnterior = Console.ForegroundColor;
            Console.ForegroundColor = ConsoleColor.Gray;
            Console.WriteLine($"[DEBUG] {DateTime.Now:HH:mm:ss} - {mensagem}");
            Console.ForegroundColor = corAnterior;
        }
    }
}
