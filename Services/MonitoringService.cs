using System.Diagnostics;
using System.Net.NetworkInformation;
using System.Reactive.Subjects;
using Domain;

namespace Services;

public class MonitoringService : IMonitoringService, IDisposable
{
    private readonly Subject<NetworkUsageSample> _networkUsageStream = new();
    private readonly IUsageRepository _repository;
    private readonly Timer _timer;
    private readonly Dictionary<int, ProcessNetworkTracker> _processTrackers = new();
    private bool _isMonitoring;
    private long _lastTotalReceived;
    private long _lastTotalSent;
    private DateTime _lastSampleTime = DateTime.UtcNow;

    public MonitoringService(IUsageRepository repository)
    {
        _repository = repository;
        _timer = new Timer(OnTimerElapsed, null, Timeout.Infinite, Timeout.Infinite);
    }

    public IObservable<NetworkUsageSample> NetworkUsageStream => _networkUsageStream;

    public Task StartMonitoringAsync()
    {
        if (_isMonitoring) return Task.CompletedTask;

        _isMonitoring = true;
        
        // Initialize baseline
        InitializeBaseline();
        
        _timer.Change(1000, 2000); // Sample every 2 seconds for more responsive updates
        return Task.CompletedTask;
    }

    public Task StopMonitoringAsync()
    {
        if (!_isMonitoring) return Task.CompletedTask;

        _isMonitoring = false;
        _timer.Change(Timeout.Infinite, Timeout.Infinite);
        return Task.CompletedTask;
    }
    
    private void InitializeBaseline()
    {
        var (totalReceived, totalSent) = GetTotalNetworkBytes();
        _lastTotalReceived = totalReceived;
        _lastTotalSent = totalSent;
        _lastSampleTime = DateTime.UtcNow;
    }

    private void OnTimerElapsed(object? state)
    {
        if (!_isMonitoring) return;

        try
        {
            var samples = CollectNetworkSamples();
            if (samples.Any())
            {
                foreach (var sample in samples)
                {
                    _networkUsageStream.OnNext(sample);
                }
                _ = _repository.InsertBatchAsync(samples);
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Monitoring error: {ex.Message}");
        }
    }

    private (long received, long sent) GetTotalNetworkBytes()
    {
        long totalReceived = 0;
        long totalSent = 0;
        
        try
        {
            var interfaces = NetworkInterface.GetAllNetworkInterfaces()
                .Where(ni => ni.OperationalStatus == OperationalStatus.Up &&
                            ni.NetworkInterfaceType != NetworkInterfaceType.Loopback &&
                            ni.NetworkInterfaceType != NetworkInterfaceType.Tunnel);

            foreach (var ni in interfaces)
            {
                try
                {
                    var stats = ni.GetIPv4Statistics();
                    totalReceived += stats.BytesReceived;
                    totalSent += stats.BytesSent;
                }
                catch
                {
                    // Skip interfaces that can't be read
                }
            }
        }
        catch
        {
            // Ignore errors
        }
        
        return (totalReceived, totalSent);
    }

    private IEnumerable<NetworkUsageSample> CollectNetworkSamples()
    {
        var samples = new List<NetworkUsageSample>();
        var timestamp = DateTime.UtcNow;
        var elapsed = (timestamp - _lastSampleTime).TotalSeconds;
        if (elapsed < 0.5) return samples; // Too soon
        
        // Get current total network bytes
        var (currentReceived, currentSent) = GetTotalNetworkBytes();
        
        // Calculate delta
        var deltaReceived = Math.Max(0, currentReceived - _lastTotalReceived);
        var deltaSent = Math.Max(0, currentSent - _lastTotalSent);
        
        _lastTotalReceived = currentReceived;
        _lastTotalSent = currentSent;
        _lastSampleTime = timestamp;
        
        // Only continue if there was actual network activity
        if (deltaReceived == 0 && deltaSent == 0)
            return samples;

        // Get all processes with potential network activity
        var networkProcesses = GetNetworkProcesses();
        
        if (!networkProcesses.Any())
            return samples;

        // Track and update process activity
        var activeProcessIds = new HashSet<int>();
        
        foreach (var proc in networkProcesses)
        {
            try
            {
                var processId = proc.Id;
                var processName = proc.ProcessName;
                activeProcessIds.Add(processId);
                
                if (!_processTrackers.TryGetValue(processId, out var tracker))
                {
                    tracker = new ProcessNetworkTracker(processId, processName);
                    _processTrackers[processId] = tracker;
                }
                
                tracker.LastSeen = timestamp;
                tracker.IsActive = true;
            }
            catch
            {
                // Process may have exited
            }
        }
        
        // Mark inactive processes
        foreach (var tracker in _processTrackers.Values.Where(t => !activeProcessIds.Contains(t.ProcessId)))
        {
            if ((timestamp - tracker.LastSeen).TotalSeconds > 10)
            {
                tracker.IsActive = false;
            }
        }
        
        // Distribute network usage to active processes (weighted by previous activity)
        var activeTrackers = _processTrackers.Values.Where(t => t.IsActive).ToList();
        if (!activeTrackers.Any())
            return samples;
        
        // Calculate weights based on process type (browsers get more weight)
        var totalWeight = activeTrackers.Sum(t => t.GetWeight());
        
        foreach (var tracker in activeTrackers)
        {
            var weight = tracker.GetWeight() / totalWeight;
            var procReceived = (long)(deltaReceived * weight);
            var procSent = (long)(deltaSent * weight);
            
            if (procReceived > 0 || procSent > 0)
            {
                tracker.TotalReceived += procReceived;
                tracker.TotalSent += procSent;
                
                samples.Add(new NetworkUsageSample(
                    timestamp,
                    tracker.ProcessName,
                    procReceived,
                    procSent,
                    tracker.ProcessId));
            }
        }

        // Cleanup old inactive trackers
        var toRemove = _processTrackers
            .Where(kvp => !kvp.Value.IsActive && (timestamp - kvp.Value.LastSeen).TotalMinutes > 5)
            .Select(kvp => kvp.Key)
            .ToList();
        
        foreach (var id in toRemove)
        {
            _processTrackers.Remove(id);
        }

        return samples;
    }

    private List<Process> GetNetworkProcesses()
    {
        var processes = new List<Process>();
        
        try
        {
            foreach (var proc in Process.GetProcesses())
            {
                try
                {
                    // Include browsers and apps likely to use network
                    var name = proc.ProcessName.ToLowerInvariant();
                    
                    var isNetworkProcess = 
                        name.Contains("chrome") ||
                        name.Contains("firefox") ||
                        name.Contains("edge") ||
                        name.Contains("opera") ||
                        name.Contains("brave") ||
                        name.Contains("msedge") ||
                        name.Contains("iexplore") ||
                        name.Contains("discord") ||
                        name.Contains("slack") ||
                        name.Contains("teams") ||
                        name.Contains("zoom") ||
                        name.Contains("skype") ||
                        name.Contains("spotify") ||
                        name.Contains("steam") ||
                        name.Contains("epic") ||
                        name.Contains("onedrive") ||
                        name.Contains("dropbox") ||
                        name.Contains("code") ||
                        name.Contains("node") ||
                        name.Contains("dotnet") ||
                        name.Contains("python") ||
                        name.Contains("git") ||
                        name.Contains("curl") ||
                        name.Contains("wget") ||
                        name.Contains("outlook") ||
                        name.Contains("thunderbird") ||
                        name.Contains("torrent") ||
                        !string.IsNullOrEmpty(proc.MainWindowTitle);
                    
                    if (isNetworkProcess)
                    {
                        processes.Add(proc);
                    }
                }
                catch
                {
                    // Skip processes that can't be accessed
                }
            }
        }
        catch
        {
            // Ignore errors
        }
        
        return processes;
    }

    public void Dispose()
    {
        StopMonitoringAsync().Wait();
        _timer.Dispose();
        _networkUsageStream.Dispose();
    }
    
    private class ProcessNetworkTracker
    {
        public int ProcessId { get; }
        public string ProcessName { get; }
        public long TotalReceived { get; set; }
        public long TotalSent { get; set; }
        public DateTime LastSeen { get; set; }
        public bool IsActive { get; set; }
        
        public ProcessNetworkTracker(int processId, string processName)
        {
            ProcessId = processId;
            ProcessName = processName;
            LastSeen = DateTime.UtcNow;
            IsActive = true;
        }
        
        public double GetWeight()
        {
            var name = ProcessName.ToLowerInvariant();
            
            // Browsers typically use more bandwidth
            if (name.Contains("chrome") || name.Contains("firefox") || 
                name.Contains("edge") || name.Contains("msedge"))
                return 3.0;
            
            // Streaming/communication apps
            if (name.Contains("spotify") || name.Contains("discord") || 
                name.Contains("teams") || name.Contains("zoom"))
                return 2.5;
            
            // Cloud sync
            if (name.Contains("onedrive") || name.Contains("dropbox"))
                return 2.0;
            
            // Development tools
            if (name.Contains("code") || name.Contains("node") || name.Contains("git"))
                return 1.5;
            
            return 1.0;
        }
    }
}