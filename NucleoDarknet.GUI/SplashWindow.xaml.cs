using System;
using System.Windows;
using System.Windows.Media.Imaging;

namespace NucleoDarknet.GUI;

public partial class SplashWindow : Window
{
    public SplashWindow()
    {
        InitializeComponent();
        LoadLogo();
    }

    private void LoadLogo()
    {
        try
        {
            // Try to load confuso.png from project directory
            string[] possiblePaths = new[]
            {
                // Relative to executable
                System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "confuso.png"),
                // One level up
                System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "confuso.png"),
                // Project root
                System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "..", "confuso.png"),
            };

            foreach (var path in possiblePaths)
            {
                if (System.IO.File.Exists(path))
                {
                    var bitmap = new BitmapImage();
                    bitmap.BeginInit();
                    bitmap.UriSource = new Uri(path, UriKind.Absolute);
                    bitmap.CacheOption = BitmapCacheOption.OnLoad;
                    bitmap.EndInit();
                    LogoImage.Source = bitmap;
                    return;
                }
            }

            // If not found, show placeholder
            LogoImage.ToolTip = "confuso.png not found";
        }
        catch (Exception ex)
        {
            LogoImage.ToolTip = $"Error loading image: {ex.Message}";
        }
    }

    public void UpdateLoadingText(string text)
    {
        LoadingTextBlock.Text = text;
    }
}
