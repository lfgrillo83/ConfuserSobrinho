using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using dnlib.DotNet;
using NucleoDarknet.Core.Logging;

namespace NucleoDarknet.Core
{
    /// <summary>
    /// Contexto de execução compartilhado entre todas as fases
    /// Contém estado global, serviços e configurações
    /// </summary>
    public class ContextoExecucao : IDisposable
    {
        /// <summary>
        /// Logger para mensagens
        /// </summary>
        private ILoggerOscurecimento _logger = null!;
        public ILoggerOscurecimento Logger
        {
            get => _logger ?? throw new InvalidOperationException("Logger não foi inicializado");
            set => _logger = value ?? throw new ArgumentNullException(nameof(value), "Logger não pode ser nulo");
        }

        /// <summary>
        /// Assemblies carregados
        /// </summary>
        private List<ModuleDefMD> _modulos = null!;
        public List<ModuleDefMD> Modulos
        {
            get => _modulos ?? new List<ModuleDefMD>();
            set => _modulos = value ?? throw new ArgumentNullException(nameof(value), "Modulos não pode ser nulo");
        }

        /// <summary>
        /// Indica se este contexto é o DONO dos módulos em <see cref="Modulos"/>.
        ///
        /// Padrão: false (módulos emprestados). Normalmente quem carrega os módulos
        /// é o <see cref="AssemblyLoader"/>, que já os descarta no próprio Dispose.
        /// Se o contexto também os descartasse, o módulo seria liberado enquanto o
        /// chamador ainda precisa dele — por exemplo para gravá-lo em disco depois
        /// de aplicar as proteções, o que provocava NullReferenceException dentro do
        /// ModuleWriter do dnlib.
        ///
        /// Defina como true apenas quando o contexto for realmente o proprietário.
        /// </summary>
        public bool PossuiModulos { get; set; } = false;

        /// <summary>
        /// Resolvedor de assemblies (dnlib)
        /// </summary>
        public AssemblyResolver Resolvedor { get; set; }

        /// <summary>
        /// Token para cancelamento de operação
        /// </summary>
        public CancellationToken TokenCancelamento { get; set; }

        /// <summary>
        /// Diretório base
        /// </summary>
        public string DiretorioBase { get; set; }

        /// <summary>
        /// Diretório de saída
        /// </summary>
        public string DiretorioSaida { get; set; }

        /// <summary>
        /// Registro de serviços (Service Locator)
        /// </summary>
        public RegistroServicos Registry { get; set; }

        /// <summary>
        /// Anotações de metadados (key-value para cada símbolo)
        /// </summary>
        public AnotadorMetadados Anotacoes { get; set; }

        /// <summary>
        /// Data/hora de início
        /// </summary>
        public DateTime DataInicio { get; set; }

        public ContextoExecucao()
        {
            _modulos = new List<ModuleDefMD>();
            Resolvedor = new AssemblyResolver();
            TokenCancelamento = CancellationToken.None;
            Registry = new RegistroServicos();
            Anotacoes = new AnotadorMetadados();
            DataInicio = DateTime.Now;
            _logger = new LoggerConsole();
            DiretorioBase = System.Environment.CurrentDirectory;
            DiretorioSaida = System.IO.Path.Combine(DiretorioBase, "output");
        }

        /// <summary>
        /// Verifica se foi solicitado cancelamento
        /// </summary>
        public void VerificarCancelamento()
        {
            if (TokenCancelamento.IsCancellationRequested)
            {
                throw new OperationCanceledException("Operação cancelada pelo usuário");
            }
        }

        /// <summary>
        /// Libera recursos (módulos, resolvedor)
        /// </summary>
        public void Dispose()
        {
            // Descartar módulos apenas se este contexto for o proprietário.
            // Módulos emprestados (carregados pelo AssemblyLoader) continuam válidos
            // após o Dispose do contexto, pois o chamador ainda pode precisar gravá-los.
            if (Modulos != null)
            {
                if (PossuiModulos)
                {
                    foreach (var modulo in Modulos)
                    {
                        (modulo as IDisposable)?.Dispose();
                    }
                }
                Modulos.Clear();
            }

            // Descartar resolvedor
            (Resolvedor as IDisposable)?.Dispose();
        }
    }
}

