using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using UI.Helpers;

namespace UI.Converters;

public class BytesToReadableConverter : IValueConverter
{
    private static readonly string[] SizeSuffixes = { "B", "KB", "MB", "GB", "TB" };

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is not long bytes || bytes == 0)
            return "0 B";

        var magnitude = (int)Math.Log(bytes, 1024);
        magnitude = Math.Min(magnitude, SizeSuffixes.Length - 1);
        
        var adjustedSize = bytes / Math.Pow(1024, magnitude);
        return $"{adjustedSize:N1} {SizeSuffixes[magnitude]}";
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}

/// <summary>
/// Converts bytes per second to a readable speed string (KB/s, MB/s, etc.)
/// </summary>
public class SpeedConverter : IValueConverter
{
    private static readonly string[] SpeedSuffixes = { "B/s", "KB/s", "MB/s", "GB/s" };

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        double bytesPerSecond = value switch
        {
            double d => d,
            long l => l,
            int i => i,
            _ => 0
        };

        if (bytesPerSecond < 1)
            return "0 B/s";

        var magnitude = (int)Math.Log(bytesPerSecond, 1024);
        magnitude = Math.Min(magnitude, SpeedSuffixes.Length - 1);
        
        var adjustedSpeed = bytesPerSecond / Math.Pow(1024, magnitude);
        return $"{adjustedSpeed:N1} {SpeedSuffixes[magnitude]}";
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}

public class BoolToStatusConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is bool isMonitoring)
            return isMonitoring ? "● Monitoring" : "○ Stopped";
        return "○ Unknown";
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}

public class BoolToColorConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is bool isActive)
            return isActive ? "#22C55E" : "#EF4444";
        return "#6B7280";
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}

public class InverseBoolConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is bool b)
            return !b;
        return false;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is bool b)
            return !b;
        return false;
    }
}

/// <summary>
/// Converts a boolean to Visibility (true = Visible, false = Collapsed)
/// </summary>
public class BoolToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is bool b)
            return b ? Visibility.Visible : Visibility.Collapsed;
        return Visibility.Collapsed;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is Visibility v)
            return v == Visibility.Visible;
        return false;
    }
}

/// <summary>
/// Converts a process name to its icon
/// </summary>
public class ProcessNameToIconConverter : IValueConverter
{
    public object? Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is string processName)
        {
            return ProcessIconService.GetProcessIcon(processName);
        }
        return null;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}

/// <summary>
/// Converts a file path to its icon
/// </summary>
public class PathToIconConverter : IValueConverter
{
    public object? Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is string path)
        {
            return ProcessIconService.GetIconFromPath(path);
        }
        return null;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}