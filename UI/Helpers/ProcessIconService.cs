using System.Collections.Concurrent;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace UI.Helpers;

/// <summary>
/// Service for extracting and caching process icons
/// </summary>
public static class ProcessIconService
{
    private static readonly ConcurrentDictionary<string, ImageSource?> _iconCache = new();
    private static readonly ImageSource? _defaultIcon;
    
    static ProcessIconService()
    {
        // Create a default icon for processes without icons
        _defaultIcon = CreateDefaultIcon();
    }
    
    /// <summary>
    /// Get the icon for a process
    /// </summary>
    public static ImageSource? GetProcessIcon(string processName)
    {
        if (string.IsNullOrEmpty(processName))
            return _defaultIcon;
        
        // Check cache first
        if (_iconCache.TryGetValue(processName, out var cachedIcon))
            return cachedIcon;
        
        try
        {
            // Try to find the process and get its icon
            var processes = Process.GetProcessesByName(Path.GetFileNameWithoutExtension(processName));
            if (processes.Length > 0)
            {
                var process = processes[0];
                var path = GetProcessPath(process);
                
                if (!string.IsNullOrEmpty(path) && File.Exists(path))
                {
                    using var icon = Icon.ExtractAssociatedIcon(path);
                    if (icon != null)
                    {
                        var imageSource = Imaging.CreateBitmapSourceFromHIcon(
                            icon.Handle,
                            Int32Rect.Empty,
                            BitmapSizeOptions.FromEmptyOptions());
                        
                        imageSource.Freeze(); // Make it thread-safe
                        _iconCache[processName] = imageSource;
                        return imageSource;
                    }
                }
            }
        }
        catch
        {
            // Ignore errors and use default icon
        }
        
        // Cache and return default icon
        _iconCache[processName] = _defaultIcon;
        return _defaultIcon;
    }
    
    /// <summary>
    /// Get the icon for a process by path
    /// </summary>
    public static ImageSource? GetIconFromPath(string? executablePath)
    {
        if (string.IsNullOrEmpty(executablePath))
            return _defaultIcon;
        
        // Check cache first
        if (_iconCache.TryGetValue(executablePath, out var cachedIcon))
            return cachedIcon;
        
        try
        {
            if (File.Exists(executablePath))
            {
                using var icon = Icon.ExtractAssociatedIcon(executablePath);
                if (icon != null)
                {
                    var imageSource = Imaging.CreateBitmapSourceFromHIcon(
                        icon.Handle,
                        Int32Rect.Empty,
                        BitmapSizeOptions.FromEmptyOptions());
                    
                    imageSource.Freeze();
                    _iconCache[executablePath] = imageSource;
                    return imageSource;
                }
            }
        }
        catch
        {
            // Ignore errors
        }
        
        _iconCache[executablePath] = _defaultIcon;
        return _defaultIcon;
    }
    
    /// <summary>
    /// Clear the icon cache
    /// </summary>
    public static void ClearCache()
    {
        _iconCache.Clear();
    }
    
    private static string? GetProcessPath(Process process)
    {
        try
        {
            return process.MainModule?.FileName;
        }
        catch
        {
            // Access denied or process exited
            return null;
        }
    }
    
    private static ImageSource CreateDefaultIcon()
    {
        try
        {
            // Create a simple default icon
            var drawingVisual = new DrawingVisual();
            using (var dc = drawingVisual.RenderOpen())
            {
                var brush = new SolidColorBrush(System.Windows.Media.Color.FromRgb(137, 180, 250)); // Catppuccin blue
                var pen = new System.Windows.Media.Pen(brush, 1);
                
                dc.DrawEllipse(brush, pen, new System.Windows.Point(8, 8), 6, 6);
            }
            
            var renderTarget = new RenderTargetBitmap(16, 16, 96, 96, PixelFormats.Pbgra32);
            renderTarget.Render(drawingVisual);
            renderTarget.Freeze();
            
            return renderTarget;
        }
        catch
        {
            return null!;
        }
    }
}
