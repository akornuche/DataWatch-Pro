using System.Windows;
using Core;
using Data;
using Services;
using UI.ViewModels;

namespace UI;

public partial class App : System.Windows.Application
{
    private SQLiteContext? _context;
    private MonitoringService? _monitoringService;
    private MainWindow? _mainWindow;
    private MainWindowViewModel? _viewModel;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Initialize logging first
        try
        {
            LoggingService.Initialize();
            LoggingService.Info("DataWatch Pro starting up...");
        }
        catch
        {
            // Continue even if logging fails
        }

        // Initialize services
        var settings = AppSettings.Load();
        _context = new SQLiteContext();
        var repository = new UsageRepository(_context);
        _monitoringService = new MonitoringService(repository);

        // Create main window with ViewModel
        _mainWindow = new MainWindow();
        _viewModel = new MainWindowViewModel(_monitoringService, repository, settings);
        _mainWindow.DataContext = _viewModel;
        
        // Set as main window
        MainWindow = _mainWindow;

        // Start monitoring automatically
        _ = _viewModel.StartMonitoringCommand.ExecuteAsync(null);

        // Handle startup minimized
        if (settings.StartMinimized)
        {
            _mainWindow.WindowState = System.Windows.WindowState.Minimized;
            if (settings.MinimizeToTray)
            {
                _mainWindow.Hide();
            }
            else
            {
                _mainWindow.Show();
            }
        }
        else
        {
            _mainWindow.Show();
        }
        
        LoggingService.Info("DataWatch Pro startup complete");
    }

    protected override void OnExit(ExitEventArgs e)
    {
        LoggingService.Info("DataWatch Pro shutting down...");
        _viewModel?.Dispose();
        _monitoringService?.Dispose();
        _context?.Dispose();
        LoggingService.Shutdown();
        base.OnExit(e);
    }
}