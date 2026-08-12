using System.Windows;

namespace NucleoDarknet.GUI.Dialogs;

public partial class LoopUnrollingConfigDialog : Window
{
    public LoopUnrollingConfigDialog()
    {
        InitializeComponent();
        UnrollingFactorSlider.ValueChanged += (s, e) => UnrollingFactorValueText.Text = $"{(int)e.NewValue}x";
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
