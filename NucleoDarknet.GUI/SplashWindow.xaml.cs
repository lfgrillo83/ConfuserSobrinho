using System.Windows;

namespace NucleoDarknet.GUI;

public partial class SplashWindow : Window
{
    public SplashWindow()
    {
        InitializeComponent();
    }

    public void UpdateLoadingText(string text)
    {
        LoadingTextBlock.Text = text;
    }
}
