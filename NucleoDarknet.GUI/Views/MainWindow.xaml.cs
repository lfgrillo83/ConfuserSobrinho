using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using Microsoft.Win32;
using NucleoDarknet.Core;
using NucleoDarknet.GUI.Dialogs;
using NucleoDarknet.GUI.Services;

namespace NucleoDarknet.GUI.Views;

public partial class MainWindow : Window
{
    private CancellationTokenSource? _cancellationTokenSource;
    private readonly ObfuscationService _obfuscationService;

    public MainWindow()
    {
        InitializeComponent();
        _obfuscationService = new ObfuscationService();
        _obfuscationService.ProgressChanged += (progress, message) => UpdateProgress(progress, message);
        _obfuscationService.LogMessage += (message) => AppendLog(message);
    }

    private void BrowseInputButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Filter = ".NET Assemblies (*.dll;*.exe)|*.dll;*.exe|All files (*.*)|*.*",
            Title = "Select Assembly to Obfuscate"
        };

        if (dialog.ShowDialog() == true)
        {
            InputPathTextBox.Text = dialog.FileName;
            AppendLog($"Input selected: {dialog.FileName}");

            // Auto-generate output path
            var outputPath = Path.Combine(
                Path.GetDirectoryName(dialog.FileName) ?? "",
                $"{Path.GetFileNameWithoutExtension(dialog.FileName)}_obfuscado{Path.GetExtension(dialog.FileName)}"
            );
            OutputPathTextBox.Text = outputPath;
            AppendLog($"Output path: {outputPath}");
        }
    }

    private void BrowseOutputButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new SaveFileDialog
        {
            Filter = ".NET Assemblies (*.dll;*.exe)|*.dll;*.exe|All files (*.*)|*.*",
            Title = "Save Obfuscated Assembly",
            DefaultExt = Path.GetExtension(InputPathTextBox.Text)
        };

        if (dialog.ShowDialog() == true)
        {
            OutputPathTextBox.Text = dialog.FileName;
            AppendLog($"Output path changed: {dialog.FileName}");
        }
    }

    private void RenamingConfig_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new RenamingConfigDialog { Owner = this };
        dialog.ShowDialog();
        AppendLog("Renaming configuration opened");
    }

    private void ControlFlowConfig_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new ControlFlowConfigDialog { Owner = this };
        dialog.ShowDialog();
        AppendLog("Control Flow configuration opened");
    }

    private void LoopUnrollingConfig_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new LoopUnrollingConfigDialog { Owner = this };
        dialog.ShowDialog();
        AppendLog("Loop Unrolling configuration opened");
    }

    private void AntiTamperConfig_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new AntiTamperConfigDialog { Owner = this };
        dialog.ShowDialog();
        AppendLog("Anti-Tamper configuration opened");
    }

    private async void ObfuscateButton_Click(object sender, RoutedEventArgs e)
    {
        // Validation
        if (string.IsNullOrWhiteSpace(InputPathTextBox.Text))
        {
            MessageBox.Show("Please select an input assembly", "Validation",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            AppendLog("ERROR: No input assembly selected");
            return;
        }

        if (!File.Exists(InputPathTextBox.Text))
        {
            MessageBox.Show("Input assembly file not found", "Error",
                MessageBoxButton.OK, MessageBoxImage.Error);
            AppendLog($"ERROR: File not found: {InputPathTextBox.Text}");
            return;
        }

        if (string.IsNullOrWhiteSpace(OutputPathTextBox.Text))
        {
            MessageBox.Show("Please select an output path", "Validation",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            AppendLog("ERROR: No output path selected");
            return;
        }

        // Check if at least one protection is enabled
        bool anyProtectionEnabled = RenamingCheckBox.IsChecked == true ||
                                   ControlFlowCheckBox.IsChecked == true ||
                                   LoopUnrollingCheckBox.IsChecked == true ||
                                   AntiTamperCheckBox.IsChecked == true;

        if (!anyProtectionEnabled)
        {
            MessageBox.Show("Please enable at least one protection", "Validation",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            AppendLog("ERROR: No protections enabled");
            return;
        }

        // Disable UI
        ObfuscateButton.IsEnabled = false;
        CancelButton.IsEnabled = true;
        RenamingCheckBox.IsEnabled = false;
        ControlFlowCheckBox.IsEnabled = false;
        LoopUnrollingCheckBox.IsEnabled = false;
        AntiTamperCheckBox.IsEnabled = false;
        InputPathTextBox.IsEnabled = false;
        OutputPathTextBox.IsEnabled = false;

        _cancellationTokenSource = new CancellationTokenSource();

        try
        {
            AppendLog("Starting obfuscation...");
            ProgressBar.Value = 0;
            StatusTextBlock.Text = "Initializing...";

            var protections = new List<string>();
            if (RenamingCheckBox.IsChecked == true)
                protections.Add("Renaming");
            if (ControlFlowCheckBox.IsChecked == true)
                protections.Add("ControlFlow");
            if (LoopUnrollingCheckBox.IsChecked == true)
                protections.Add("LoopUnrolling");
            if (AntiTamperCheckBox.IsChecked == true)
                protections.Add("AntiTamper");

            AppendLog($"Selected protections: {string.Join(", ", protections)}");

            var result = await _obfuscationService.ObfuscateAssemblyAsync(
                InputPathTextBox.Text,
                OutputPathTextBox.Text,
                protections,
                _cancellationTokenSource.Token
            );

            if (result.Success)
            {
                ProgressBar.Value = 100;
                AppendLog("✓ Obfuscation completed successfully!");
                StatusTextBlock.Text = "Completed";

                MessageBox.Show(
                    $"Assembly obfuscated successfully!\n\nOutput: {OutputPathTextBox.Text}",
                    "Success",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information
                );
            }
            else
            {
                AppendLog($"ERROR: {result.ErrorMessage}");
                StatusTextBlock.Text = "Error";
                MessageBox.Show($"An error occurred:\n\n{result.ErrorMessage}", "Error",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        catch (OperationCanceledException)
        {
            AppendLog("Obfuscation cancelled by user");
            StatusTextBlock.Text = "Cancelled";
        }
        catch (Exception ex)
        {
            AppendLog($"ERROR: {ex.Message}");
            StatusTextBlock.Text = "Error";

            MessageBox.Show($"An error occurred:\n\n{ex.Message}", "Error",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            ObfuscateButton.IsEnabled = true;
            CancelButton.IsEnabled = false;
            RenamingCheckBox.IsEnabled = true;
            ControlFlowCheckBox.IsEnabled = true;
            LoopUnrollingCheckBox.IsEnabled = true;
            AntiTamperCheckBox.IsEnabled = true;
            InputPathTextBox.IsEnabled = true;
            OutputPathTextBox.IsEnabled = true;

            _cancellationTokenSource?.Dispose();
            _cancellationTokenSource = null;
        }
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        _cancellationTokenSource?.Cancel();
        CancelButton.IsEnabled = false;
        AppendLog("Cancellation requested...");
    }

    private void UpdateProgress(int progress, string message)
    {
        Dispatcher.Invoke(() =>
        {
            ProgressBar.Value = progress;
            StatusTextBlock.Text = message;
        });
    }

    private void AppendLog(string message)
    {
        Dispatcher.Invoke(() =>
        {
            var timestamp = DateTime.Now.ToString("HH:mm:ss");
            LogTextBlock.Text += $"[{timestamp}] {message}\n";

            // Auto-scroll to bottom
            // Using a scroll viewer parent to auto-scroll
        });
    }
}
