namespace Domain;

public record NetworkUsageSample(
    DateTime Timestamp,
    string ProcessName,
    long BytesReceived,
    long BytesSent,
    int ProcessId);

public record DailyUsageStats(
    string ProcessName,
    DateTime Date,
    long TotalBytesReceived,
    long TotalBytesSent);

public record ProcessInfo(
    int ProcessId,
    string ProcessName,
    bool IsActive);

/// <summary>
/// Represents top bandwidth users
/// </summary>
public record TopUserStats(
    string ProcessName,
    long TotalBytesReceived,
    long TotalBytesSent,
    long TotalBytes)
{
    public int Rank { get; init; }
    public long TotalDownload => TotalBytesReceived;
    public long TotalUpload => TotalBytesSent;
    public double PercentOfTotal { get; init; }
};

/// <summary>
/// Hourly aggregated usage statistics
/// </summary>
public record HourlyUsageStats(
    DateTime Hour,
    long TotalBytesReceived,
    long TotalBytesSent);

/// <summary>
/// Weekly report summary
/// </summary>
public record WeeklyReport(
    DateTime StartDate,
    DateTime EndDate,
    long TotalBytesDownloaded,
    long TotalBytesUploaded,
    List<TopUserStats> TopUsers,
    DateTime PeakHour);

/// <summary>
/// Real-time process network activity with speed calculation
/// </summary>
public record ProcessNetworkActivity(
    int ProcessId,
    string ProcessName,
    string? ExecutablePath,
    long BytesReceived,
    long BytesSent,
    double DownloadSpeedBytesPerSecond,
    double UploadSpeedBytesPerSecond,
    DateTime LastActivity);

/// <summary>
/// Network interface information
/// </summary>
public record NetworkInterfaceInfo(
    string Id,
    string Name,
    string Description,
    long BytesReceived,
    long BytesSent,
    bool IsUp);