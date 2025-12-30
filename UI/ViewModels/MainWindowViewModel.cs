using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Reactive.Linq;
using System.Text;
using System.Windows.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Core;
using Domain;
using Services;
using UI.Helpers;
using Application = System.Windows.Application;
using MessageBox = System.Windows.MessageBox;
using MessageBoxButton = System.Windows.MessageBoxButton;
using MessageBoxImage = System.Windows.MessageBoxImage;
using MessageBoxResult = System.Windows.MessageBoxResult;

namespace UI.ViewModels;

public partial class MainWindowViewModel : ObservableObject
{
    private readonly IMonitoringService _monitoringService;
    private readonly IUsageRepository _repository;
    private readonly AppSettings _settings;
    private readonly ReportService _reportService;
    private readonly FirewallService _firewallService;
    private readonly NotificationService _notificationService;
    private readonly Dictionary<int, ProcessUsageViewModel> _processViewModels = new();
    private readonly Dictionary<string, ProcessGroupViewModel> _processGroups = new();
    private readonly object _lock = new();
    private System.Timers.Timer? _cleanupTimer;
    private System.Timers.Timer? _alertCheckTimer;

    [ObservableProperty]
    private ObservableCollection<ProcessGroupViewModel> processGroups = new();

    [ObservableProperty]
    private bool isMonitoring;

    [ObservableProperty]
    private int selectedTabIndex;

    [ObservableProperty]
    private long totalSessionDownload;

    [ObservableProperty]
    private long totalSessionUpload;

    [ObservableProperty]
    private int activeProcessCount;

    [ObservableProperty]
    private string statusMessage = "Ready";

    [ObservableProperty]
    private ChartViewModel? chartViewModel;

    [ObservableProperty]
    private SettingsViewModel? settingsViewModel;

    [ObservableProperty]
    private ProcessUsageViewModel? selectedProcess;
    
    // Top users for dashboard widget
    [ObservableProperty]
    private ObservableCollection<TopUserStats> topUsers = new();
    
    // Current download/upload speed
    [ObservableProperty]
    private double currentDownloadSpeed;
    
    [ObservableProperty]
    private double currentUploadSpeed;
    
    /// <summary>
    /// App icon for header display
    /// </summary>
    public BitmapImage AppIcon => IconGenerator.GetAppIconImage();

    public MainWindowViewModel(IMonitoringService monitoringService, IUsageRepository repository, AppSettings settings)
    {
        _monitoringService = monitoringService;
        _repository = repository;
        _settings = settings;
        _reportService = new ReportService(repository);
        _firewallService = new FirewallService();
        _notificationService = new NotificationService();

        // Initialize sub view models
        ChartViewModel = new ChartViewModel(repository);
        SettingsViewModel = new SettingsViewModel(settings);

        // Subscribe to network usage stream with UI thread marshaling
        _monitoringService.NetworkUsageStream
            .ObserveOn(System.Reactive.Concurrency.TaskPoolScheduler.Default)
            .Buffer(TimeSpan.FromSeconds(1))
            .Where(samples => samples.Any())
            .Subscribe(OnNetworkUsageBatch);
        
        // Set up data retention cleanup timer (runs hourly)
        _cleanupTimer = new System.Timers.Timer(TimeSpan.FromHours(1).TotalMilliseconds);
        _cleanupTimer.Elapsed += async (s, e) => await CleanupOldDataAsync();
        _cleanupTimer.Start();
        
        // Set up bandwidth alert check timer (runs every 30 seconds)
        _alertCheckTimer = new System.Timers.Timer(TimeSpan.FromSeconds(30).TotalMilliseconds);
        _alertCheckTimer.Elapsed += (s, e) => CheckBandwidthAlerts();
        _alertCheckTimer.Start();
        
        // Load top users on start
        _ = LoadTopUsersAsync();
    }

    private void OnNetworkUsageBatch(IList<NetworkUsageSample> samples)
    {
        Application.Current?.Dispatcher.Invoke(() =>
        {
            // Calculate current speed based on this batch
            var batchDownload = samples.Sum(s => s.BytesReceived);
            var batchUpload = samples.Sum(s => s.BytesSent);
            CurrentDownloadSpeed = batchDownload; // bytes per second (1-second buffer)
            CurrentUploadSpeed = batchUpload;
            
            foreach (var sample in samples)
            {
                ProcessSample(sample);
            }
            UpdateTotals();
        });
    }
    
    private async Task CleanupOldDataAsync()
    {
        try
        {
            var deleted = await _repository.CleanupOldRecordsAsync(_settings.DataRetentionHours);
            if (deleted > 0)
            {
                Application.Current?.Dispatcher.Invoke(() =>
                {
                    StatusMessage = $"Cleaned up {deleted} old records";
                });
            }
        }
        catch (Exception ex)
        {
            Core.LoggingService.Error("Failed to cleanup old data", ex);
        }
    }
    
    private void CheckBandwidthAlerts()
    {
        if (!_settings.EnableBandwidthAlerts)
            return;
        
        var thresholdBytes = _settings.BandwidthAlertThresholdMB * 1024L * 1024L;
        
        lock (_lock)
        {
            foreach (var process in _processViewModels.Values)
            {
                var totalBytes = process.SessionTotalDownload + process.SessionTotalUpload;
                if (totalBytes > thresholdBytes && !process.AlertShown)
                {
                    process.AlertShown = true;
                    _notificationService.ShowBandwidthAlert(
                        process.ProcessName, 
                        totalBytes, 
                        thresholdBytes);
                }
            }
        }
    }
    
    private async Task LoadTopUsersAsync()
    {
        try
        {
            var start = DateTime.UtcNow.AddHours(-24);
            var end = DateTime.UtcNow;
            var users = await _repository.GetTopUsersAsync(start, end, _settings.TopUsersCount);
            
            Application.Current?.Dispatcher.Invoke(() =>
            {
                TopUsers.Clear();
                foreach (var user in users)
                {
                    TopUsers.Add(user);
                }
            });
        }
        catch (Exception ex)
        {
            Core.LoggingService.Error("Failed to load top users", ex);
        }
    }

    private void ProcessSample(NetworkUsageSample sample)
    {
        lock (_lock)
        {
            // Get or create process view model
            if (!_processViewModels.TryGetValue(sample.ProcessId, out var processVm))
            {
                processVm = new ProcessUsageViewModel
                {
                    ProcessName = sample.ProcessName,
                    ProcessId = sample.ProcessId
                };
                _processViewModels[sample.ProcessId] = processVm;

                // Add to appropriate group
                var groupName = GetGroupName(sample.ProcessName);
                if (!_processGroups.TryGetValue(groupName, out var groupVm))
                {
                    groupVm = new ProcessGroupViewModel { GroupName = groupName };
                    _processGroups[groupName] = groupVm;
                    ProcessGroups.Add(groupVm);
                }
                groupVm.Processes.Add(processVm);
            }

            // Update process totals
            processVm.UpdateSessionTotals(sample.BytesReceived, sample.BytesSent);

            // Update group totals
            var group = _processGroups.Values.FirstOrDefault(g => g.Processes.Contains(processVm));
            group?.UpdateTotals();
        }
    }

    private void UpdateTotals()
    {
        TotalSessionDownload = _processViewModels.Values.Sum(p => p.SessionTotalDownload);
        TotalSessionUpload = _processViewModels.Values.Sum(p => p.SessionTotalUpload);
        ActiveProcessCount = _processViewModels.Values.Count(p => p.IsActive);
    }

    private string GetGroupName(string processName)
    {
        var lower = processName.ToLowerInvariant();
        
        if (lower.Contains("chrome") || lower.Contains("firefox") || 
            lower.Contains("edge") || lower.Contains("opera") || lower.Contains("brave"))
            return "🌐 Web Browsers";
        
        if (lower.Contains("code") || lower.Contains("devenv") || 
            lower.Contains("rider") || lower.Contains("idea") || lower.Contains("studio"))
            return "💻 Development Tools";
        
        if (lower.Contains("discord") || lower.Contains("slack") || 
            lower.Contains("teams") || lower.Contains("zoom") || lower.Contains("skype"))
            return "💬 Communication";
        
        if (lower.Contains("spotify") || lower.Contains("vlc") || 
            lower.Contains("netflix") || lower.Contains("youtube"))
            return "🎵 Media";
        
        if (lower.Contains("steam") || lower.Contains("epic") || lower.Contains("game"))
            return "🎮 Gaming";
        
        return "📁 Other Applications";
    }

    [RelayCommand]
    private async Task StartMonitoring()
    {
        await _monitoringService.StartMonitoringAsync();
        IsMonitoring = true;
        StatusMessage = "Monitoring started...";
    }

    [RelayCommand]
    private async Task StopMonitoring()
    {
        await _monitoringService.StopMonitoringAsync();
        IsMonitoring = false;
        StatusMessage = "Monitoring stopped";
    }

    [RelayCommand]
    private void ClearInactiveProcesses()
    {
        lock (_lock)
        {
            foreach (var group in ProcessGroups.ToList())
            {
                var inactiveProcesses = group.Processes.Where(p => !p.IsActive).ToList();
                foreach (var process in inactiveProcesses)
                {
                    group.Processes.Remove(process);
                    _processViewModels.Remove(process.ProcessId);
                }

                if (!group.Processes.Any())
                {
                    ProcessGroups.Remove(group);
                    _processGroups.Remove(group.GroupName);
                }
            }
        }
        StatusMessage = "Inactive processes cleared";
    }

    [RelayCommand]
    private void ClearAllData()
    {
        lock (_lock)
        {
            ProcessGroups.Clear();
            _processGroups.Clear();
            _processViewModels.Clear();
            TotalSessionDownload = 0;
            TotalSessionUpload = 0;
            ActiveProcessCount = 0;
        }
        StatusMessage = "All session data cleared";
    }

    [RelayCommand]
    private void KillSelectedProcess()
    {
        if (SelectedProcess == null) return;

        try
        {
            var process = Process.GetProcessById(SelectedProcess.ProcessId);
            var result = MessageBox.Show(
                $"Are you sure you want to terminate '{SelectedProcess.ProcessName}'?",
                "Confirm Kill Process",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result == MessageBoxResult.Yes)
            {
                process.Kill();
                SelectedProcess.MarkAsInactive();
                StatusMessage = $"Process '{SelectedProcess.ProcessName}' terminated";
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Failed to kill process: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    [RelayCommand]
    private async Task ExportToCsv()
    {
        try
        {
            var dialog = new Microsoft.Win32.SaveFileDialog
            {
                Filter = "CSV files (*.csv)|*.csv|All files (*.*)|*.*",
                DefaultExt = ".csv",
                FileName = $"DataWatch_Export_{DateTime.Now:yyyyMMdd_HHmmss}"
            };

            if (dialog.ShowDialog() == true)
            {
                var sb = new StringBuilder();
                sb.AppendLine("Process Name,PID,Download (Bytes),Upload (Bytes),Status,Last Activity");

                foreach (var group in ProcessGroups)
                {
                    foreach (var process in group.Processes)
                    {
                        sb.AppendLine($"\"{process.ProcessName}\",{process.ProcessId},{process.SessionTotalDownload},{process.SessionTotalUpload},{process.StatusText},{process.LastActivity:g}");
                    }
                }

                await File.WriteAllTextAsync(dialog.FileName, sb.ToString());
                StatusMessage = $"Data exported to {Path.GetFileName(dialog.FileName)}";
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Export failed: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    [RelayCommand]
    private void RefreshChart()
    {
        ChartViewModel?.LoadChartDataCommand.Execute(null);
        StatusMessage = "Chart data refreshed";
    }
    
    [RelayCommand]
    private async Task GenerateWeeklyReport()
    {
        try
        {
            StatusMessage = "Generating weekly report...";
            var filePath = await _reportService.GenerateWeeklyReportAsync();
            
            // Open the report file
            Process.Start(new ProcessStartInfo(filePath) { UseShellExecute = true });
            StatusMessage = "Weekly report generated and opened";
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Failed to generate report: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            Core.LoggingService.Error("Failed to generate weekly report", ex);
        }
    }
    
    [RelayCommand]
    private async Task GenerateMonthlyReport()
    {
        try
        {
            StatusMessage = "Generating monthly report...";
            var filePath = await _reportService.GenerateMonthlyReportAsync();
            
            // Open the report file
            Process.Start(new ProcessStartInfo(filePath) { UseShellExecute = true });
            StatusMessage = "Monthly report generated and opened";
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Failed to generate report: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            Core.LoggingService.Error("Failed to generate monthly report", ex);
        }
    }
    
    [RelayCommand]
    private async Task BlockSelectedProcess()
    {
        if (SelectedProcess == null) return;
        
        try
        {
            var result = MessageBox.Show(
                $"Are you sure you want to block network access for '{SelectedProcess.ProcessName}'?\n\n" +
                "This will create Windows Firewall rules to block all network traffic.\n" +
                "Administrator privileges may be required.",
                "Confirm Block Process",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);
            
            if (result == MessageBoxResult.Yes)
            {
                // Try to get the executable path
                string? processPath = null;
                try
                {
                    var process = Process.GetProcessById(SelectedProcess.ProcessId);
                    processPath = process.MainModule?.FileName;
                }
                catch
                {
                    // Process may have exited or we don't have access
                }
                
                if (string.IsNullOrEmpty(processPath))
                {
                    MessageBox.Show(
                        "Could not determine the executable path for this process.\n" +
                        "The process may have exited or requires elevated permissions.",
                        "Cannot Block Process",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);
                    return;
                }
                
                var success = await _firewallService.BlockProcessAsync(processPath, SelectedProcess.ProcessName);
                
                if (success)
                {
                    SelectedProcess.IsBlocked = true;
                    StatusMessage = $"Network access blocked for '{SelectedProcess.ProcessName}'";
                }
                else
                {
                    MessageBox.Show(
                        "Failed to create firewall rules.\n" +
                        "Please run the application as Administrator.",
                        "Firewall Error",
                        MessageBoxButton.OK,
                        MessageBoxImage.Error);
                }
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Failed to block process: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            Core.LoggingService.Error("Failed to block process", ex);
        }
    }
    
    [RelayCommand]
    private async Task UnblockSelectedProcess()
    {
        if (SelectedProcess == null) return;
        
        try
        {
            var success = await _firewallService.UnblockProcessAsync(SelectedProcess.ProcessName);
            
            if (success)
            {
                SelectedProcess.IsBlocked = false;
                StatusMessage = $"Network access restored for '{SelectedProcess.ProcessName}'";
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Failed to unblock process: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            Core.LoggingService.Error("Failed to unblock process", ex);
        }
    }
    
    [RelayCommand]
    private async Task RefreshTopUsers()
    {
        await LoadTopUsersAsync();
        StatusMessage = "Top users refreshed";
    }

    public void MarkProcessInactive(int processId)
    {
        if (_processViewModels.TryGetValue(processId, out var vm))
        {
            vm.MarkAsInactive();
        }
    }
    
    public void Dispose()
    {
        _cleanupTimer?.Stop();
        _cleanupTimer?.Dispose();
        _alertCheckTimer?.Stop();
        _alertCheckTimer?.Dispose();
    }
}