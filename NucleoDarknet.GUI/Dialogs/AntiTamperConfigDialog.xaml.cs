using System.Windows;

namespace NucleoDarknet.GUI.Dialogs;

public partial class AntiTamperConfigDialog : Window
{
    public AntiTamperConfigDialog()
    {
        InitializeComponent();
        CoverageSlider.ValueChanged += (s, e) => CoverageValueText.Text = $"{(int)e.NewValue}%";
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
