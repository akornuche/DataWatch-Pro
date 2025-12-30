using System.Runtime.InteropServices;

namespace Services;

/// <summary>
/// Service for sending Windows toast notifications for bandwidth alerts
/// </summary>
public class NotificationService
{
    [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern int MessageBox(IntPtr hWnd, string text, string caption, uint type);
    
    private const uint MB_ICONWARNING = 0x30;
    
    private DateTime _lastAlertTime = DateTime.MinValue;
    private readonly TimeSpan _alertCooldown = TimeSpan.FromMinutes(5);
    
    /// <summary>
    /// Show a bandwidth alert notification
    /// </summary>
    public void ShowBandwidthAlert(string processName, long bytesUsed, long thresholdBytes)
    {
        // Prevent alert spam with cooldown
        if (DateTime.Now - _lastAlertTime < _alertCooldown)
            return;
        
        _lastAlertTime = DateTime.Now;
        
        var usedMB = bytesUsed / (1024.0 * 1024.0);
        var thresholdMB = thresholdBytes / (1024.0 * 1024.0);
        
        var message = $"Process '{processName}' has used {usedMB:F1} MB of bandwidth.\n\n" +
                      $"This exceeds your threshold of {thresholdMB:F0} MB.\n\n" +
                      "Consider reviewing this application's network usage.";
        
        // Show message box on a background thread to avoid blocking
        Task.Run(() =>
        {
            MessageBox(IntPtr.Zero, message, "DataWatch Pro - Bandwidth Alert", MB_ICONWARNING);
        });
    }
    
    /// <summary>
    /// Show a general notification
    /// </summary>
    public void ShowNotification(string title, string message)
    {
        Task.Run(() =>
        {
            MessageBox(IntPtr.Zero, message, $"DataWatch Pro - {title}", MB_ICONWARNING);
        });
    }
}
