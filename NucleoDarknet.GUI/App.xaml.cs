using System.Windows;
using NucleoDarknet.GUI.Views;

namespace NucleoDarknet.GUI;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        MainWindow = new MainWindow();
        MainWindow.Show();
    }
}
