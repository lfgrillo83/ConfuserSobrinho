using System;
using System.Windows;
using Microsoft.Win32;

namespace NucleoDarknet.GUI;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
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
            LogTextBlock.Text += $"[{DateTime.Now:HH:mm:ss}] Selected: {dialog.FileName}\n";
        }
    }

    private void BrowseOutputButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new SaveFileDialog
        {
            Filter = ".NET Assemblies (*.dll;*.exe)|*.dll;*.exe|All files (*.*)|*.*",
            Title = "Save Obfuscated Assembly",
            DefaultExt = ".dll"
        };

        if (dialog.ShowDialog() == true)
        {
            OutputPathTextBox.Text = dialog.FileName;
            LogTextBlock.Text += $"[{DateTime.Now:HH:mm:ss}] Output: {dialog.FileName}\n";
        }
    }

    private void RenamingConfig_Click(object sender, RoutedEventArgs e)
    {
        LogTextBlock.Text += $"[{DateTime.Now:HH:mm:ss}] Renaming config clicked\n";
        MessageBox.Show("Renaming configuration coming soon...", "Info", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void ControlFlowConfig_Click(object sender, RoutedEventArgs e)
    {
        LogTextBlock.Text += $"[{DateTime.Now:HH:mm:ss}] Control Flow config clicked\n";
        MessageBox.Show("Control Flow configuration coming soon...", "Info", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void LoopUnrollingConfig_Click(object sender, RoutedEventArgs e)
    {
        LogTextBlock.Text += $"[{DateTime.Now:HH:mm:ss}] Loop Unrolling config clicked\n";
        MessageBox.Show("Loop Unrolling configuration coming soon...", "Info", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void AntiTamperConfig_Click(object sender, RoutedEventArgs e)
    {
        LogTextBlock.Text += $"[{DateTime.Now:HH:mm:ss}] Anti-Tamper config clicked\n";
        MessageBox.Show("Anti-Tamper configuration coming soon...", "Info", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void ObfuscateButton_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(InputPathTextBox.Text) || InputPathTextBox.Text == "Select assembly...")
        {
            LogTextBlock.Text += $"[{DateTime.Now:HH:mm:ss}] Error: Please select an input assembly\n";
            MessageBox.Show("Please select an input assembly", "Validation Error", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (string.IsNullOrWhiteSpace(OutputPathTextBox.Text) || OutputPathTextBox.Text == "Output assembly path...")
        {
            LogTextBlock.Text += $"[{DateTime.Now:HH:mm:ss}] Error: Please select output path\n";
            MessageBox.Show("Please select an output path", "Validation Error", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        LogTextBlock.Text += $"[{DateTime.Now:HH:mm:ss}] Starting obfuscation...\n";
        LogTextBlock.Text += $"[{DateTime.Now:HH:mm:ss}] Input: {InputPathTextBox.Text}\n";
        LogTextBlock.Text += $"[{DateTime.Now:HH:mm:ss}] Output: {OutputPathTextBox.Text}\n";
        LogTextBlock.Text += $"[{DateTime.Now:HH:mm:ss}] Protections: ";

        var protections = "";
        if (RenamingCheckBox.IsChecked == true) protections += "Renaming ";
        if (ControlFlowCheckBox.IsChecked == true) protections += "ControlFlow ";
        if (LoopUnrollingCheckBox.IsChecked == true) protections += "LoopUnrolling ";
        if (AntiTamperCheckBox.IsChecked == true) protections += "AntiTamper";

        LogTextBlock.Text += protections + "\n";
        LogTextBlock.Text += $"[{DateTime.Now:HH:mm:ss}] Obfuscation pipeline ready for implementation\n";

        MessageBox.Show("Obfuscation engine integration coming in next phase!", "Info", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        LogTextBlock.Text += $"[{DateTime.Now:HH:mm:ss}] Obfuscation cancelled\n";
    }
}
