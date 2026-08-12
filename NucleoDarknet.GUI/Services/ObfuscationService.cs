using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NucleoDarknet.Core;
using NucleoDarknet.Core.API;
using NucleoDarknet.Core.Logging;

namespace NucleoDarknet.GUI.Services;

public class ObfuscationResult
{
    public bool Success { get; set; }
    public string? ErrorMessage { get; set; }
}

public class ObfuscationService
{
    public event Action<int, string>? ProgressChanged;
    public event Action<string>? LogMessage;

    private class GUILogger : ILoggerOscurecimento
    {
        private readonly Action<string> _logAction;

        public GUILogger(Action<string> logAction)
        {
            _logAction = logAction;
        }

        public void Info(string mensagem) => _logAction($"[INFO] {mensagem}");
        public void Debug(string mensagem) => _logAction($"[DEBUG] {mensagem}");
        public void Aviso(string mensagem) => _logAction($"[WARN] {mensagem}");
        public void Erro(string mensagem) => _logAction($"[ERROR] {mensagem}");
    }

    public async Task<ObfuscationResult> ObfuscateAssemblyAsync(
        string inputPath,
        string outputPath,
        List<string> protections,
        CancellationToken cancellationToken)
    {
        return await Task.Run(() => ObfuscateAssembly(inputPath, outputPath, protections, cancellationToken), cancellationToken);
    }

    private ObfuscationResult ObfuscateAssembly(
        string inputPath,
        string outputPath,
        List<string> protections,
        CancellationToken cancellationToken)
    {
        try
        {
            LogMessage?.Invoke("Creating obfuscation orchestrator...");
            var logger = new GUILogger(message => LogMessage?.Invoke(message));
            var orchestrator = new OrquestradorProtecoes(logger);

            LogMessage?.Invoke($"Loading assembly from: {inputPath}");
            ProgressChanged?.Invoke(15, "Loading assembly...");

            // Create protection instances based on selection
            var protecoesLista = new List<ProtecaoBase>();

            LogMessage?.Invoke($"Selected protections: {string.Join(", ", protections)}");

            if (protections.Contains("Renaming"))
            {
                LogMessage?.Invoke("Adding Renaming protection...");
                // TODO: Create actual Renaming protection instance
                // protecoesLista.Add(new ProtecaoRenaming());
            }

            if (protections.Contains("ControlFlow"))
            {
                LogMessage?.Invoke("Adding Control Flow protection...");
                // TODO: Create actual ControlFlow protection instance
                // protecoesLista.Add(new ProtecaoFluxoControle());
            }

            if (protections.Contains("LoopUnrolling"))
            {
                LogMessage?.Invoke("Adding Loop Unrolling protection...");
                // TODO: Create actual LoopUnrolling protection instance
                // protecoesLista.Add(new ProtecaoDesdobramentoLaco());
            }

            if (protections.Contains("AntiTamper"))
            {
                LogMessage?.Invoke("Adding Anti-Tamper protection...");
                // TODO: Create actual AntiTamper protection instance
                // protecoesLista.Add(new ProtecaoAntiTamper());
            }

            if (!protecoesLista.Any())
            {
                return new ObfuscationResult
                {
                    Success = false,
                    ErrorMessage = "No valid protections selected"
                };
            }

            ProgressChanged?.Invoke(30, "Applying protections...");
            LogMessage?.Invoke($"Applying {protecoesLista.Count} protections...");

            orchestrator.AplicarProtecoes(inputPath, protecoesLista, outputPath);

            ProgressChanged?.Invoke(90, "Finalizing...");
            LogMessage?.Invoke("Obfuscation completed!");

            ProgressChanged?.Invoke(100, "Done");

            return new ObfuscationResult { Success = true };
        }
        catch (OperationCanceledException)
        {
            LogMessage?.Invoke("Operation cancelled by user");
            return new ObfuscationResult
            {
                Success = false,
                ErrorMessage = "Operation cancelled by user"
            };
        }
        catch (Exception ex)
        {
            LogMessage?.Invoke($"Exception occurred: {ex.Message}");
            return new ObfuscationResult
            {
                Success = false,
                ErrorMessage = $"Obfuscation failed: {ex.Message}"
            };
        }
    }
}
