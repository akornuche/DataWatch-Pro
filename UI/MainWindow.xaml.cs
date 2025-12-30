using System.ComponentModel;
using System.Windows;
using Core;
using UI.Helpers;

namespace UI;

public partial class MainWindow : Window
{
    private bool _isExiting;
    private readonly AppSettings _settings;

    public MainWindow()
    {
        InitializeComponent();
        _settings = AppSettings.Load();
        
        // Set the window icon
        try
        {
            Icon = IconGenerator.GetAppIconImage();
            
            // Set the tray icon
            if (TrayIcon != null)
            {
                TrayIcon.Icon = IconGenerator.GetAppIcon();
            }
        }
        catch (Exception ex)
        {
            LoggingService.Warning($"Failed to set icons: {ex.Message}");
        }
    }

    private void Window_StateChanged(object sender, EventArgs e)
    {
        if (WindowState == WindowState.Minimized && _settings.MinimizeToTray)
        {
            Hide();
        }
    }

    private void Window_Closing(object sender, CancelEventArgs e)
    {
        if (!_isExiting && _settings.MinimizeToTray)
        {
            e.Cancel = true;
            Hide();
        }
    }

    private void ShowWindow_Click(object sender, RoutedEventArgs e)
    {
        Show();
        WindowState = WindowState.Normal;
        Activate();
    }
    
    private void ThemeToggle_Changed(object sender, RoutedEventArgs e)
    {
        // Save settings when theme toggle changes
        if (DataContext is UI.ViewModels.MainWindowViewModel vm && vm.SettingsViewModel != null)
        {
            vm.SettingsViewModel.SaveSettingsCommand.Execute(null);
        }
    }

    private void Exit_Click(object sender, RoutedEventArgs e)
    {
        _isExiting = true;
        System.Windows.Application.Current.Shutdown();
    }
}