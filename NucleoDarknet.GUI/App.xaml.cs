using System;
using System.IO;
using System.Windows;

namespace NucleoDarknet.GUI;

public partial class App : Application
{
    private static readonly string LogPath =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                     "ConfuserSobrinho",
                     "gui_error.log");

    public App()
    {
        AppDomain.CurrentDomain.UnhandledException += (s, e) =>
        {
            LogError($"Unhandled Exception: {e.ExceptionObject}");
        };

        DispatcherUnhandledException += (s, e) =>
        {
            LogError($"Dispatcher Exception: {e.Exception}");
            e.Handled = true;
        };
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        try
        {
            LogError($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] Application starting...");

            base.OnStartup(e);

            // Show splash screen
            LogError($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] Creating splash window...");
            var splash = new SplashWindow();
            splash.UpdateLoadingText("Loading core engine...");
            splash.Show();

            // Simulate loading
            System.Threading.Thread.Sleep(1500);

            LogError($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] Creating main window...");
            splash.UpdateLoadingText("Creating interface...");
            System.Threading.Thread.Sleep(500);

            MainWindow = new MainWindow();

            LogError($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] Showing main window...");
            MainWindow.Show();

            // Close splash
            splash.Close();

            LogError($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] Application started successfully!");
        }
        catch (Exception ex)
        {
            LogError($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] FATAL ERROR: {ex}");
            MessageBox.Show(
                $"Failed to start application:\n\n{ex.Message}\n\nSee log file for details:\n{LogPath}",
                "ConfuserSobrinho — Startup Error",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            Shutdown(1);
        }
    }

    private static void LogError(string message)
    {
        try
        {
            var dir = Path.GetDirectoryName(LogPath);
            if (!Directory.Exists(dir))
                Directory.CreateDirectory(dir!);

            File.AppendAllText(LogPath, message + Environment.NewLine);
        }
        catch
        {
            // Ignore logging errors
        }
    }
}
