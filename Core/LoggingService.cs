using Serilog;
using Serilog.Events;

namespace Core;

public static class LoggingService
{
    private static ILogger? _logger;
    private static bool _initialized;
    
    public static ILogger? Logger => _logger;
    
    public static void Initialize()
    {
        if (_initialized) return;
        
        try
        {
            var logFolder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "DataWatchPro",
                "logs");
            
            Directory.CreateDirectory(logFolder);
            
            var logPath = Path.Combine(logFolder, "datawatch-.log");
                
            _logger = new LoggerConfiguration()
                .MinimumLevel.Debug()
                .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
                .Enrich.FromLogContext()
                .Enrich.WithThreadId()
                .WriteTo.Console(
                    outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj}{NewLine}{Exception}")
                .WriteTo.File(
                    logPath,
                    rollingInterval: RollingInterval.Day,
                    retainedFileCountLimit: 7,
                    outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] {Message:lj}{NewLine}{Exception}")
                .CreateLogger();
            
            _initialized = true;
            _logger.Information("DataWatch Pro logging initialized");
        }
        catch
        {
            // Silently fail if logging can't be initialized
        }
    }
    
    public static void Shutdown()
    {
        _logger?.Information("DataWatch Pro shutting down");
        Log.CloseAndFlush();
    }
    
    public static void Info(string message)
    {
        try { _logger?.Information(message); } catch { }
    }
    
    public static void Debug(string message)
    {
        try { _logger?.Debug(message); } catch { }
    }
    
    public static void Warning(string message)
    {
        try { _logger?.Warning(message); } catch { }
    }
    
    public static void Error(string message, Exception? ex = null)
    {
        try
        {
            if (ex != null)
                _logger?.Error(ex, message);
            else
                _logger?.Error(message);
        }
        catch { }
    }
}