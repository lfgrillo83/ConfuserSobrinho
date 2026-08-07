using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using dnlib.DotNet;
using NucleoDarknet.Core.Logging;

namespace NucleoDarknet.Core
{
    /// <summary>
    /// Motor principal de oscurecimento
    /// Orquestra o pipeline de processamento de assemblies
    /// </summary>
    public static class MotorOscurecimento
    {
        private static readonly string Versao = "1.0-Alpha";

        /// <summary>
        /// Executa o motor com os parâmetros especificados
        /// </summary>
        public static Task Executar(ParametrosMotor parametros, CancellationToken? token = null)
        {
            return Task.Run(() =>
            {
                if (parametros == null)
                    throw new ArgumentNullException(nameof(parametros));

                var tokenFinal = token ?? CancellationToken.None;

                try
                {
                    var contexto = CriarContextoExecucao(parametros, tokenFinal);

                    // Verificar cancelamento no início
                    contexto.VerificarCancelamento();

                    ExibirInformacoes(contexto);

                    contexto.Logger.Info("Iniciando oscurecimento de assemblies...");

                    // TODO: Implementar fases do pipeline
                    // 1. Carregar assemblies
                    contexto.VerificarCancelamento();

                    // 2. Aplicar proteções
                    contexto.VerificarCancelamento();

                    // 3. Escrever assemblies oscurecidos
                    contexto.VerificarCancelamento();

                    // 4. Salvar em disco
                    contexto.VerificarCancelamento();

                    contexto.Logger.Info("Oscurecimento concluído com sucesso!");
                    ExibirEstatisticas(contexto);
                }
                catch (OperationCanceledException ex)
                {
                    parametros.Logger?.Aviso($"Operação cancelada: {ex.Message}");
                    throw;
                }
                catch (Exception ex)
                {
                    parametros.Logger?.Erro($"Erro fatal: {ex.Message}");
                    throw;
                }
            }, token ?? CancellationToken.None);
        }

        /// <summary>
        /// Cria o contexto de execução
        /// </summary>
        private static ContextoExecucao CriarContextoExecucao(ParametrosMotor parametros,
            CancellationToken token)
        {
            var contexto = new ContextoExecucao
            {
                Logger = parametros.Logger,
                DiretorioBase = parametros.DiretorioBase,
                DiretorioSaida = parametros.DiretorioSaida,
                TokenCancelamento = token
            };

            // Criar diretório de saída se não existir
            if (!Directory.Exists(contexto.DiretorioSaida))
            {
                Directory.CreateDirectory(contexto.DiretorioSaida);
            }

            return contexto;
        }

        /// <summary>
        /// Exibe informações do motor
        /// </summary>
        private static void ExibirInformacoes(ContextoExecucao contexto)
        {
            contexto.Logger.Info("=================================================");
            contexto.Logger.Info($"ConfuserSobrinho v{Versao}");
            contexto.Logger.Info("Obfuscador .NET Avançado");
            contexto.Logger.Info("=================================================");
            contexto.Logger.Info($"Diretório Base: {contexto.DiretorioBase}");
            contexto.Logger.Info($"Diretório Saída: {contexto.DiretorioSaida}");
            contexto.Logger.Info($"Timestamp: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            contexto.Logger.Info("=================================================");
        }

        /// <summary>
        /// Exibe estatísticas após execução
        /// </summary>
        private static void ExibirEstatisticas(ContextoExecucao contexto)
        {
            var duracao = DateTime.Now - contexto.DataInicio;

            contexto.Logger.Info("=================================================");
            contexto.Logger.Info("ESTATÍSTICAS");
            contexto.Logger.Info("=================================================");
            contexto.Logger.Info($"Assemblies processados: {contexto.Modulos.Count}");
            contexto.Logger.Info($"Tempo total: {duracao.TotalSeconds:F2}s");
            contexto.Logger.Info("=================================================");
        }
    }
}
