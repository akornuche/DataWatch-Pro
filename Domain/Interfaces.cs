using Domain;

namespace Domain;

public interface IUsageRepository
{
    Task InsertBatchAsync(IEnumerable<NetworkUsageSample> samples);
    Task<IEnumerable<NetworkUsageSample>> GetRecordsAsync(DateTime start, DateTime end);
    Task<IEnumerable<DailyUsageStats>> GetDailyStatsByAppAsync(DateTime start, DateTime end);
    Task<int> CleanupOldRecordsAsync(int retentionHours);
    Task<IEnumerable<TopUserStats>> GetTopUsersAsync(DateTime start, DateTime end, int count);
    Task<IEnumerable<HourlyUsageStats>> GetHourlyStatsAsync(DateTime start, DateTime end);
    Task<WeeklyReport> GetWeeklyReportAsync();
}

public interface IMonitoringService
{
    IObservable<NetworkUsageSample> NetworkUsageStream { get; }
    Task StartMonitoringAsync();
    Task StopMonitoringAsync();
}

/// <summary>
/// Interface for real-time per-process network monitoring with speed tracking
/// </summary>
public interface INetworkMonitor
{
    /// <summary>
    /// Get all current process network activities
    /// </summary>
    IEnumerable<ProcessNetworkActivity> GetCurrentActivities();
    
    /// <summary>
    /// Start monitoring network traffic
    /// </summary>
    Task StartAsync();
    
    /// <summary>
    /// Stop monitoring
    /// </summary>
    Task StopAsync();
    
    /// <summary>
    /// Event fired when network activity is detected
    /// </summary>
    event EventHandler<ProcessNetworkActivity>? ActivityDetected;
    
    /// <summary>
    /// Whether the monitor is using ETW (true) or fallback (false)
    /// </summary>
    bool IsEtwEnabled { get; }
}

/// <summary>
/// Interface for firewall management
/// </summary>
public interface IFirewallService
{
    /// <summary>
    /// Block network access for a specific process
    /// </summary>
    Task<bool> BlockProcessAsync(string processPath, string ruleName);
    
    /// <summary>
    /// Unblock a previously blocked process
    /// </summary>
    Task<bool> UnblockProcessAsync(string ruleName);
    
    /// <summary>
    /// Check if a rule exists
    /// </summary>
    Task<bool> RuleExistsAsync(string ruleName);
    
    /// <summary>
    /// Get all DataWatch-created rules
    /// </summary>
    Task<IEnumerable<string>> GetManagedRulesAsync();
}