using System.Collections.ObjectModel;
using System.Net.NetworkInformation;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Core;
using Services;

namespace UI.ViewModels;

public partial class SettingsViewModel : ObservableObject
{
    private readonly AppSettings _settings;
    private readonly NetworkInterfaceService _networkService;

    [ObservableProperty]
    private int _sampleIntervalSeconds;

    [ObservableProperty]
    private bool _minimizeToTray;

    [ObservableProperty]
    private bool _startMinimized;

    [ObservableProperty]
    private int _maxInactiveProcesses;

    [ObservableProperty]
    private bool _startWithWindows;

    [ObservableProperty]
    private bool _showNotifications;

    [ObservableProperty]
    private string _statusMessage = string.Empty;
    
    // New settings
    [ObservableProperty]
    private int _dataRetentionHours;
    
    [ObservableProperty]
    private bool _isDarkTheme;
    
    [ObservableProperty]
    private bool _enableBandwidthAlerts;
    
    [ObservableProperty]
    private long _bandwidthAlertThresholdMB;
    
    [ObservableProperty]
    private string? _selectedNetworkInterface;
    
    [ObservableProperty]
    private bool _showProcessIcons;
    
    [ObservableProperty]
    private int _topUsersCount;
    
    [ObservableProperty]
    private ObservableCollection<NetworkInterfaceItem> _networkInterfaces = new();
    
    public SettingsViewModel(AppSettings settings)
    {
        _settings = settings;
        _networkService = new NetworkInterfaceService();
        LoadSettings();
        LoadNetworkInterfaces();
    }

    private void LoadSettings()
    {
        SampleIntervalSeconds = _settings.SampleIntervalSeconds;
        MinimizeToTray = _settings.MinimizeToTray;
        StartMinimized = _settings.StartMinimized;
        MaxInactiveProcesses = _settings.MaxInactiveProcesses;
        StartWithWindows = _settings.StartWithWindows;
        DataRetentionHours = _settings.DataRetentionHours;
        IsDarkTheme = _settings.IsDarkTheme;
        EnableBandwidthAlerts = _settings.EnableBandwidthAlerts;
        BandwidthAlertThresholdMB = _settings.BandwidthAlertThresholdMB;
        SelectedNetworkInterface = _settings.SelectedNetworkInterface;
        ShowProcessIcons = _settings.ShowProcessIcons;
        TopUsersCount = _settings.TopUsersCount;
    }
    
    private void LoadNetworkInterfaces()
    {
        NetworkInterfaces.Clear();
        NetworkInterfaces.Add(new NetworkInterfaceItem("", "All Interfaces"));
        
        foreach (var iface in _networkService.GetAllInterfaces())
        {
            NetworkInterfaces.Add(new NetworkInterfaceItem(iface.Id, $"{iface.Name} ({(iface.IsUp ? "Up" : "Down")})"));
        }
    }

    [RelayCommand]
    private void SaveSettings()
    {
        _settings.SampleIntervalSeconds = SampleIntervalSeconds;
        _settings.MinimizeToTray = MinimizeToTray;
        _settings.StartMinimized = StartMinimized;
        _settings.MaxInactiveProcesses = MaxInactiveProcesses;
        _settings.StartWithWindows = StartWithWindows;
        _settings.DataRetentionHours = DataRetentionHours;
        _settings.IsDarkTheme = IsDarkTheme;
        _settings.EnableBandwidthAlerts = EnableBandwidthAlerts;
        _settings.BandwidthAlertThresholdMB = BandwidthAlertThresholdMB;
        _settings.SelectedNetworkInterface = SelectedNetworkInterface;
        _settings.ShowProcessIcons = ShowProcessIcons;
        _settings.TopUsersCount = TopUsersCount;
        _settings.Save();
        StatusMessage = "✓ Settings saved successfully!";
        
        // Dispatch message to update theme if changed
        OnThemeChanged?.Invoke(IsDarkTheme);
    }

    [RelayCommand]
    private void ResetToDefaults()
    {
        SampleIntervalSeconds = 5;
        MinimizeToTray = true;
        StartMinimized = false;
        MaxInactiveProcesses = 100;
        StartWithWindows = false;
        DataRetentionHours = 24;
        IsDarkTheme = true;
        EnableBandwidthAlerts = false;
        BandwidthAlertThresholdMB = 500;
        SelectedNetworkInterface = null;
        ShowProcessIcons = true;
        TopUsersCount = 5;
        StatusMessage = "↩ Settings reset to defaults";
    }
    
    [RelayCommand]
    private void RefreshNetworkInterfaces()
    {
        LoadNetworkInterfaces();
        StatusMessage = "🔄 Network interfaces refreshed";
    }
    
    // Event for theme changes
    public event Action<bool>? OnThemeChanged;
}

public record NetworkInterfaceItem(string Id, string DisplayName);
