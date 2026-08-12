using System.Windows;

namespace NucleoDarknet.GUI.Dialogs;

public partial class RenamingConfigDialog : Window
{
    public RenamingConfigDialog()
    {
        InitializeComponent();
    }

    private void OKButton_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }
}
