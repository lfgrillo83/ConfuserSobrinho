using System;
using System.Collections.Generic;
using System.Linq;
using dnlib.DotNet;
using NucleoDarknet.Core.API;
using NucleoDarknet.Core.Logging;

namespace NucleoDarknet.Core
{
    /// <summary>
    /// Orquestra a aplicação de proteções a assemblies
    /// Coordena carregamento → inicialização → aplicação → salvamento
    /// </summary>
    public class OrquestradorProtecoes : IDisposable
    {
        private readonly AssemblyLoader _loader;
        private readonly ILoggerOscurecimento _logger;
        private bool _disposed = false;

        public OrquestradorProtecoes(ILoggerOscurecimento? logger = null)
        {
            _logger = logger ?? new LoggerConsole();
            _loader = new AssemblyLoader();
        }

        /// <summary>
        /// Aplica um conjunto de proteções a um assembly
        /// </summary>
        public void AplicarProtecoes(
            string caminhoAssembly,
            IEnumerable<ProtecaoBase> protecoes,
            string? caminhoSaida = null)
        {
            ThrowIfDisposed();

            if (string.IsNullOrEmpty(caminhoAssembly))
                throw new ArgumentNullException(nameof(caminhoAssembly));

            if (protecoes == null || !protecoes.Any())
                throw new ArgumentException("Pelo menos uma proteção deve ser fornecida");

            _logger.Info($"Carregando assembly: {caminhoAssembly}");
            var modulo = _loader.Carregar(caminhoAssembly);

            AplicarProtecoesAoModulo(modulo, protecoes);

            // Determinar caminho de saída
            var saida = caminhoSaida ?? GerarCaminhoSaidaPadrao(caminhoAssembly);
            _logger.Info($"Salvando assembly: {saida}");
            _loader.Salvar(modulo, saida);

            _logger.Info("✓ Proteções aplicadas com sucesso!");
        }

        /// <summary>
        /// Aplica proteções a um módulo já carregado
        /// </summary>
        public void AplicarProtecoesAoModulo(
            ModuleDefMD modulo,
            IEnumerable<ProtecaoBase> protecoes)
        {
            if (modulo == null)
                throw new ArgumentNullException(nameof(modulo));

            if (protecoes == null || !protecoes.Any())
                throw new ArgumentException("Pelo menos uma proteção deve ser fornecida");

            // Criar contexto de execução
            var contexto = new ContextoExecucao
            {
                Logger = _logger,
                Modulos = new List<ModuleDefMD> { modulo },
                DiretorioBase = System.IO.Path.GetDirectoryName(modulo.Location) ?? "",
                DiretorioSaida = System.IO.Path.Combine(
                    System.IO.Path.GetDirectoryName(modulo.Location) ?? "",
                    "output")
            };

            try
            {
                // Criar pipeline
                var pipeline = new PipelineProtecoes(contexto);

                // Inicializar proteções e popularo pipeline
                _logger.Info($"Inicializando {protecoes.Count()} proteções...");
                foreach (var protecao in protecoes)
                {
                    contexto.Logger.Debug($"Inicializando: {protecao.Nome}");
                    protecao.Inicializar(contexto);
                    protecao.ConfigurarPipeline(pipeline);
                }

                // Preparar alvos (todos os tipos no módulo)
                var alvos = ObterAlvosDoModulo(modulo);
                _logger.Info($"Encontrados {alvos.Count} alvos para processamento");

                // Executar pipeline
                _logger.Info("Executando pipeline de proteções...");
                pipeline.ExecutarTodas(alvos);

                _logger.Info($"✓ Proteções aplicadas: {pipeline.ContarFases()} fases executadas");
            }
            finally
            {
                contexto?.Dispose();
            }
        }

        /// <summary>
        /// Obtém todos os possíveis alvos de proteção do módulo
        /// </summary>
        private List<object> ObterAlvosDoModulo(ModuleDefMD modulo)
        {
            var alvos = new List<object>();

            // Adicionar tipos (classes, structs, interfaces, enums)
            foreach (var tipo in modulo.GetTypes())
            {
                alvos.Add(tipo);

                // Adicionar métodos do tipo
                foreach (var metodo in tipo.Methods)
                {
                    alvos.Add(metodo);
                }

                // Adicionar campos do tipo
                foreach (var campo in tipo.Fields)
                {
                    alvos.Add(campo);
                }

                // Adicionar propriedades (via get/set)
                foreach (var prop in tipo.Properties)
                {
                    if (prop.GetMethod != null)
                        alvos.Add(prop.GetMethod);
                    if (prop.SetMethod != null)
                        alvos.Add(prop.SetMethod);
                }
            }

            return alvos;
        }

        /// <summary>
        /// Gera caminho de saída padrão (assembly_obfuscado.dll)
        /// </summary>
        private static string GerarCaminhoSaidaPadrao(string caminhoOriginal)
        {
            var diretorio = System.IO.Path.GetDirectoryName(caminhoOriginal);
            var nomeArquivo = System.IO.Path.GetFileNameWithoutExtension(caminhoOriginal);
            var extensao = System.IO.Path.GetExtension(caminhoOriginal);

            var novoNome = $"{nomeArquivo}_obfuscado{extensao}";
            return System.IO.Path.Combine(diretorio ?? "", novoNome);
        }

        public void Dispose()
        {
            if (_disposed)
                return;

            _loader?.Dispose();
            _disposed = true;
        }

        private void ThrowIfDisposed()
        {
            if (_disposed)
                throw new ObjectDisposedException(nameof(OrquestradorProtecoes));
        }
    }
}
