using System.Text.Json;
using Microsoft.Win32;

namespace Core;

public class AppSettings
{
    private static readonly string SettingsPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "DataWatchPro",
        "settings.json");

    private const string StartupRegistryKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run";
    private const string AppName = "DataWatchPro";

    // General Settings
    public int SampleIntervalSeconds { get; set; } = 5;
    public bool MinimizeToTray { get; set; } = true;
    public bool StartMinimized { get; set; } = false;
    public int MaxInactiveProcesses { get; set; } = 100;
    
    // Data Retention
    public int DataRetentionHours { get; set; } = 24;
    
    // Auto-start
    public bool StartWithWindows { get; set; } = false;
    
    // Theme
    public bool IsDarkTheme { get; set; } = true;
    
    // Alerts
    public bool EnableBandwidthAlerts { get; set; } = true;
    public long BandwidthAlertThresholdMB { get; set; } = 500; // Alert when app uses > 500MB
    public bool ShowNotifications { get; set; } = true;
    
    // Network Interface
    public string? SelectedNetworkInterface { get; set; } // null = all interfaces
    
    // Display
    public bool ShowProcessIcons { get; set; } = true;
    public int TopUsersCount { get; set; } = 5;

    public static AppSettings Load()
    {
        try
        {
            if (File.Exists(SettingsPath))
            {
                var json = File.ReadAllText(SettingsPath);
                var settings = JsonSerializer.Deserialize<AppSettings>(json) ?? new AppSettings();
                
                // Sync auto-start with registry
                settings.StartWithWindows = IsStartupEnabled();
                
                return settings;
            }
        }
        catch
        {
            // Ignore errors and return defaults
        }
        return new AppSettings();
    }

    public void Save()
    {
        try
        {
            var directory = Path.GetDirectoryName(SettingsPath)!;
            Directory.CreateDirectory(directory);
            var json = JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(SettingsPath, json);
            
            // Update auto-start registry
            SetStartupEnabled(StartWithWindows);
        }
        catch
        {
            // Ignore save errors
        }
    }
    
    private static bool IsStartupEnabled()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(StartupRegistryKey, false);
            return key?.GetValue(AppName) != null;
        }
        catch
        {
            return false;
        }
    }
    
    private static void SetStartupEnabled(bool enabled)
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(StartupRegistryKey, true);
            if (key == null) return;
            
            if (enabled)
            {
                var exePath = Environment.ProcessPath ?? "";
                if (!string.IsNullOrEmpty(exePath))
                {
                    key.SetValue(AppName, $"\"{exePath}\"");
                }
            }
            else
            {
                key.DeleteValue(AppName, false);
            }
        }
        catch
        {
            // Ignore registry errors
        }
    }
}