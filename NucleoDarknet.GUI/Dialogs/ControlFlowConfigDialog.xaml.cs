using System.Windows;

namespace NucleoDarknet.GUI.Dialogs;

public partial class ControlFlowConfigDialog : Window
{
    public ControlFlowConfigDialog()
    {
        InitializeComponent();
        JunkCodeSlider.ValueChanged += (s, e) => JunkCodeValueText.Text = $"{(int)e.NewValue}%";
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
