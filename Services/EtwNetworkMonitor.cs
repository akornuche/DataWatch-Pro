using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net.NetworkInformation;
using System.Reactive.Subjects;
using Core;
using Domain;
using Microsoft.Diagnostics.Tracing.Parsers;
using Microsoft.Diagnostics.Tracing.Session;

namespace Services;

/// <summary>
/// ETW-based network monitoring service that tracks actual per-process network usage
/// using Windows Event Tracing for Windows (ETW).
/// </summary>
public class EtwNetworkMonitor : IMonitoringService, IDisposable
{
    private readonly Subject<NetworkUsageSample> _networkUsageStream = new();
    private readonly IUsageRepository _repository;
    private readonly ConcurrentDictionary<int, ProcessNetworkStats> _processStats = new();
    private readonly ConcurrentDictionary<int, string> _processNames = new();
    private TraceEventSession? _session;
    private Thread? _processingThread;
    private bool _isMonitoring;
    private readonly object _lock = new();

    public EtwNetworkMonitor(IUsageRepository repository)
    {
        _repository = repository;
    }

    public IObservable<NetworkUsageSample> NetworkUsageStream => _networkUsageStream;

    public Task StartMonitoringAsync()
    {
        lock (_lock)
        {
            if (_isMonitoring) return Task.CompletedTask;
            _isMonitoring = true;
        }

        try
        {
            LoggingService.Logger.Information("Starting ETW network monitoring...");
            
            // Create ETW session (requires admin privileges)
            var sessionName = "DataWatchProNetworkSession";
            
            // Kill any existing session with the same name
            var existingSession = TraceEventSession.GetActiveSession(sessionName);
            existingSession?.Dispose();
            
            _session = new TraceEventSession(sessionName)
            {
                StopOnDispose = true
            };

            // Enable kernel network events
            _session.EnableKernelProvider(
                KernelTraceEventParser.Keywords.NetworkTCPIP);

            _processingThread = new Thread(ProcessEtwEvents)
            {
                Name = "ETW Network Monitor",
                IsBackground = true
            };
            _processingThread.Start();

            // Start periodic flushing of stats
            _ = Task.Run(FlushStatsLoopAsync);

            LoggingService.Logger.Information("ETW network monitoring started successfully");
        }
        catch (UnauthorizedAccessException ex)
        {
            LoggingService.Logger.Warning(ex, "ETW requires admin privileges, falling back to basic monitoring");
            // Fall back to basic monitoring
            _ = Task.Run(BasicMonitoringLoopAsync);
        }
        catch (Exception ex)
        {
            LoggingService.Logger.Error(ex, "Failed to start ETW monitoring, falling back to basic");
            _ = Task.Run(BasicMonitoringLoopAsync);
        }

        return Task.CompletedTask;
    }

    private void ProcessEtwEvents()
    {
        if (_session == null) return;

        var parser = _session.Source.Kernel;

        // TCP/IP Send
        parser.TcpIpSend += data =>
        {
            if (!_isMonitoring) return;
            UpdateProcessStats(data.ProcessID, 0, data.size);
        };

        // TCP/IP Receive
        parser.TcpIpRecv += data =>
        {
            if (!_isMonitoring) return;
            UpdateProcessStats(data.ProcessID, data.size, 0);
        };

        // UDP Send
        parser.UdpIpSend += data =>
        {
            if (!_isMonitoring) return;
            UpdateProcessStats(data.ProcessID, 0, data.size);
        };

        // UDP Receive
        parser.UdpIpRecv += data =>
        {
            if (!_isMonitoring) return;
            UpdateProcessStats(data.ProcessID, data.size, 0);
        };

        try
        {
            _session.Source.Process();
        }
        catch (Exception ex)
        {
            LoggingService.Logger.Error(ex, "ETW processing error");
        }
    }

    private void UpdateProcessStats(int processId, int bytesReceived, int bytesSent)
    {
        if (processId <= 0) return;

        var stats = _processStats.GetOrAdd(processId, _ => new ProcessNetworkStats());
        
        if (bytesReceived > 0)
            Interlocked.Add(ref stats.BytesReceived, bytesReceived);
        if (bytesSent > 0)
            Interlocked.Add(ref stats.BytesSent, bytesSent);
        
        stats.LastActivity = DateTime.UtcNow;
        
        // Cache process name
        if (!_processNames.ContainsKey(processId))
        {
            try
            {
                var process = Process.GetProcessById(processId);
                _processNames[processId] = process.ProcessName;
            }
            catch
            {
                _processNames[processId] = $"PID_{processId}";
            }
        }
    }

    private async Task FlushStatsLoopAsync()
    {
        while (_isMonitoring)
        {
            await Task.Delay(5000); // Flush every 5 seconds
            
            var timestamp = DateTime.UtcNow;
            var samples = new List<NetworkUsageSample>();
            
            foreach (var kvp in _processStats)
            {
                var processId = kvp.Key;
                var stats = kvp.Value;
                
                var received = Interlocked.Exchange(ref stats.BytesReceived, 0);
                var sent = Interlocked.Exchange(ref stats.BytesSent, 0);
                
                if (received > 0 || sent > 0)
                {
                    var processName = _processNames.GetValueOrDefault(processId, $"PID_{processId}");
                    
                    var sample = new NetworkUsageSample(
                        timestamp,
                        processName,
                        received,
                        sent,
                        processId);
                    
                    samples.Add(sample);
                    _networkUsageStream.OnNext(sample);
                }
            }
            
            if (samples.Any())
            {
                try
                {
                    await _repository.InsertBatchAsync(samples);
                }
                catch (Exception ex)
                {
                    LoggingService.Logger.Error(ex, "Failed to save network samples");
                }
            }
            
            // Clean up old process entries
            var cutoff = DateTime.UtcNow.AddMinutes(-5);
            foreach (var kvp in _processStats)
            {
                if (kvp.Value.LastActivity < cutoff)
                {
                    _processStats.TryRemove(kvp.Key, out _);
                    _processNames.TryRemove(kvp.Key, out _);
                }
            }
        }
    }

    private async Task BasicMonitoringLoopAsync()
    {
        LoggingService.Logger.Information("Running basic network monitoring (non-ETW)");
        
        var previousStats = new Dictionary<string, (long received, long sent)>();
        
        while (_isMonitoring)
        {
            await Task.Delay(5000);
            
            try
            {
                var timestamp = DateTime.UtcNow;
                var samples = new List<NetworkUsageSample>();
                
                // Get network interfaces
                var interfaces = NetworkInterface.GetAllNetworkInterfaces()
                    .Where(ni => ni.OperationalStatus == OperationalStatus.Up &&
                                ni.NetworkInterfaceType != NetworkInterfaceType.Loopback)
                    .ToList();

                long totalReceived = 0;
                long totalSent = 0;

                foreach (var ni in interfaces)
                {
                    var stats = ni.GetIPv4Statistics();
                    totalReceived += stats.BytesReceived;
                    totalSent += stats.BytesSent;
                }

                // Get active network processes
                var processes = Process.GetProcesses()
                    .Where(p => 
                    {
                        try
                        {
                            return !string.IsNullOrEmpty(p.MainWindowTitle) ||
                                   p.ProcessName.Contains("chrome", StringComparison.OrdinalIgnoreCase) ||
                                   p.ProcessName.Contains("firefox", StringComparison.OrdinalIgnoreCase) ||
                                   p.ProcessName.Contains("edge", StringComparison.OrdinalIgnoreCase) ||
                                   p.ProcessName.Contains("code", StringComparison.OrdinalIgnoreCase);
                        }
                        catch { return false; }
                    })
                    .ToList();

                if (processes.Any())
                {
                    foreach (var process in processes)
                    {
                        try
                        {
                            var key = $"{process.ProcessName}_{process.Id}";
                            var perProcessReceived = totalReceived / processes.Count;
                            var perProcessSent = totalSent / processes.Count;
                            
                            long deltaReceived = 0;
                            long deltaSent = 0;

                            if (previousStats.TryGetValue(key, out var prev))
                            {
                                deltaReceived = Math.Max(0, perProcessReceived - prev.received);
                                deltaSent = Math.Max(0, perProcessSent - prev.sent);
                            }

                            previousStats[key] = (perProcessReceived, perProcessSent);

                            if (deltaReceived > 0 || deltaSent > 0)
                            {
                                var sample = new NetworkUsageSample(
                                    timestamp,
                                    process.ProcessName,
                                    deltaReceived,
                                    deltaSent,
                                    process.Id);

                                samples.Add(sample);
                                _networkUsageStream.OnNext(sample);
                            }
                        }
                        catch { }
                    }
                }

                if (samples.Any())
                {
                    await _repository.InsertBatchAsync(samples);
                }
            }
            catch (Exception ex)
            {
                LoggingService.Logger.Error(ex, "Basic monitoring error");
            }
        }
    }

    public Task StopMonitoringAsync()
    {
        lock (_lock)
        {
            if (!_isMonitoring) return Task.CompletedTask;
            _isMonitoring = false;
        }

        LoggingService.Logger.Information("Stopping network monitoring...");
        
        _session?.Stop();
        _processingThread?.Join(TimeSpan.FromSeconds(5));
        
        return Task.CompletedTask;
    }

    public void Dispose()
    {
        StopMonitoringAsync().Wait();
        _session?.Dispose();
        _networkUsageStream.Dispose();
    }

    private class ProcessNetworkStats
    {
        public long BytesReceived;
        public long BytesSent;
        public DateTime LastActivity = DateTime.UtcNow;
    }
}