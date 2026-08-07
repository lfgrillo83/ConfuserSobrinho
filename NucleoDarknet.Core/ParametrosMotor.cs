using NucleoDarknet.Core.Logging;

namespace NucleoDarknet.Core
{
    /// <summary>
    /// Parâmetros de entrada para o motor de oscurecimento
    /// </summary>
    public class ParametrosMotor
    {
        /// <summary>
        /// Caminho do arquivo de projeto (.crproj)
        /// </summary>
        public string? CaminhoProjetoConfigurado { get; set; }

        /// <summary>
        /// Diretório base para buscar arquivos
        /// </summary>
        public string DiretorioBase { get; set; }

        /// <summary>
        /// Diretório para saída
        /// </summary>
        public string DiretorioSaida { get; set; }

        /// <summary>
        /// Logger para mensagens
        /// </summary>
        public ILoggerOscurecimento Logger { get; set; }

        /// <summary>
        /// Se foi iniciado por um packer
        /// </summary>
        public bool IniciadoPorPacker { get; set; }

        public ParametrosMotor()
        {
            DiretorioBase = System.Environment.CurrentDirectory;
            DiretorioSaida = System.IO.Path.Combine(DiretorioBase, "output");
            Logger = new LoggerConsole();
            IniciadoPorPacker = false;
        }
    }
}
