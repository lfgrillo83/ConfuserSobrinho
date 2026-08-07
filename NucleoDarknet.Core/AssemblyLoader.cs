using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using dnlib.DotNet;

namespace NucleoDarknet.Core
{
    /// <summary>
    /// Carrega e gerencia assemblies .NET usando dnlib
    /// Suporta carregar múltiplos assemblies com resolvedor de dependências
    /// </summary>
    public class AssemblyLoader : IDisposable
    {
        private readonly List<ModuleDefMD> _modules = new List<ModuleDefMD>();
        private readonly AssemblyResolver _resolver;
        private bool _disposed = false;

        public AssemblyLoader()
        {
            _resolver = new AssemblyResolver();
        }

        /// <summary>
        /// Carrega um assembly a partir de um caminho
        /// </summary>
        public ModuleDefMD Carregar(string caminhoAssembly)
        {
            if (string.IsNullOrEmpty(caminhoAssembly))
                throw new ArgumentNullException(nameof(caminhoAssembly));

            if (!File.Exists(caminhoAssembly))
                throw new FileNotFoundException($"Assembly não encontrado: {caminhoAssembly}");

            ThrowIfDisposed();

            var modulo = ModuleDefMD.Load(caminhoAssembly, new ModuleContext(_resolver));
            _modules.Add(modulo);

            return modulo;
        }

        /// <summary>
        /// Carrega múltiplos assemblies a partir de um diretório
        /// </summary>
        public IReadOnlyList<ModuleDefMD> CarregarDiretorio(string diretorio, string padrao = "*.dll")
        {
            if (!Directory.Exists(diretorio))
                throw new DirectoryNotFoundException($"Diretório não encontrado: {diretorio}");

            ThrowIfDisposed();

            var modulos = new List<ModuleDefMD>();
            var arquivos = Directory.GetFiles(diretorio, padrao);

            foreach (var arquivo in arquivos)
            {
                try
                {
                    var modulo = Carregar(arquivo);
                    modulos.Add(modulo);
                }
                catch (Exception ex)
                {
                    // Log erro mas continua com próximo arquivo
                    System.Diagnostics.Debug.WriteLine($"Erro ao carregar {arquivo}: {ex.Message}");
                }
            }

            return modulos.AsReadOnly();
        }

        /// <summary>
        /// Salva um módulo modificado em disco
        /// </summary>
        public void Salvar(ModuleDefMD modulo, string caminhoSaida)
        {
            if (modulo == null)
                throw new ArgumentNullException(nameof(modulo));

            if (string.IsNullOrEmpty(caminhoSaida))
                throw new ArgumentNullException(nameof(caminhoSaida));

            ThrowIfDisposed();

            // Garantir que o diretório de saída existe
            var diretorio = Path.GetDirectoryName(caminhoSaida);
            if (!string.IsNullOrEmpty(diretorio) && !Directory.Exists(diretorio))
            {
                Directory.CreateDirectory(diretorio);
            }

            // Salvar usando método padrão do dnlib
            modulo.Write(caminhoSaida);
        }

        /// <summary>
        /// Obtém todos os módulos carregados
        /// </summary>
        public IReadOnlyList<ModuleDefMD> ObterModulos() => _modules.AsReadOnly();

        /// <summary>
        /// Obtém um módulo pelo nome
        /// </summary>
        public ModuleDefMD? ObterModuloPorNome(string nome)
        {
            return _modules.FirstOrDefault(m =>
                string.Equals(m.Name.String, nome, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// Limpa todos os módulos carregados
        /// </summary>
        public void Limpar()
        {
            foreach (var modulo in _modules)
            {
                modulo?.Dispose();
            }
            _modules.Clear();
        }

        public void Dispose()
        {
            if (_disposed)
                return;

            Limpar();
            _disposed = true;
        }

        private void ThrowIfDisposed()
        {
            if (_disposed)
                throw new ObjectDisposedException(nameof(AssemblyLoader));
        }
    }
}
