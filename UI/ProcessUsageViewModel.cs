using CommunityToolkit.Mvvm.ComponentModel;
using System.Windows.Media;

namespace UI;

public partial class ProcessUsageViewModel : ObservableObject
{
    [ObservableProperty]
    private string processName = string.Empty;

    [ObservableProperty]
    private int processId;
    
    [ObservableProperty]
    private string? executablePath;

    [ObservableProperty]
    private long sessionTotalDownload;

    [ObservableProperty]
    private long sessionTotalUpload;

    [ObservableProperty]
    private bool isActive = true;

    [ObservableProperty]
    private string statusText = "Active";

    [ObservableProperty]
    private string statusColor = "#00FF00"; // Green for active

    [ObservableProperty]
    private DateTime lastActivity = DateTime.Now;
    
    // Real-time speed (bytes per second)
    [ObservableProperty]
    private double downloadSpeed;
    
    [ObservableProperty]
    private double uploadSpeed;
    
    // Firewall blocking status
    [ObservableProperty]
    private bool isBlocked;
    
    // Whether bandwidth alert has been shown for this process
    public bool AlertShown { get; set; }
    
    // Process icon (cached)
    [ObservableProperty]
    private ImageSource? processIcon;
    
    private long _previousDownload;
    private long _previousUpload;
    private DateTime _lastSpeedCalculation = DateTime.Now;

    public void UpdateSessionTotals(long downloadDelta, long uploadDelta)
    {
        SessionTotalDownload += downloadDelta;
        SessionTotalUpload += uploadDelta;
        LastActivity = DateTime.Now;
        
        // Calculate speed
        var elapsed = (DateTime.Now - _lastSpeedCalculation).TotalSeconds;
        if (elapsed >= 1.0)
        {
            DownloadSpeed = (SessionTotalDownload - _previousDownload) / elapsed;
            UploadSpeed = (SessionTotalUpload - _previousUpload) / elapsed;
            
            _previousDownload = SessionTotalDownload;
            _previousUpload = SessionTotalUpload;
            _lastSpeedCalculation = DateTime.Now;
        }
    }

    public void MarkAsInactive()
    {
        IsActive = false;
        StatusText = "Inactive";
        StatusColor = "#FF0000"; // Red for inactive
        DownloadSpeed = 0;
        UploadSpeed = 0;
    }
    
    public void LoadIcon()
    {
        if (ProcessIcon == null && !string.IsNullOrEmpty(ProcessName))
        {
            ProcessIcon = Helpers.ProcessIconService.GetProcessIcon(ProcessName);
        }
    }
}