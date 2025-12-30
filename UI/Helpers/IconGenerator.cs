using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Media.Imaging;

namespace UI.Helpers;

public static class IconGenerator
{
    private static System.Drawing.Icon? _cachedIcon;
    private static BitmapImage? _cachedBitmapImage;
    
    /// <summary>
    /// Clears cached icons (call when icon design changes)
    /// </summary>
    public static void ClearCache()
    {
        _cachedIcon = null;
        _cachedBitmapImage = null;
    }
    
    /// <summary>
    /// Gets the application icon as a System.Drawing.Icon (for Window.Icon and system tray)
    /// </summary>
    public static System.Drawing.Icon GetAppIcon()
    {
        if (_cachedIcon != null)
            return _cachedIcon;
            
        using var bitmap = CreateVerticalBarChartBitmap(64);
        var hIcon = bitmap.GetHicon();
        _cachedIcon = System.Drawing.Icon.FromHandle(hIcon);
        return _cachedIcon;
    }
    
    /// <summary>
    /// Gets the application icon as a WPF BitmapImage (for WPF Window.Icon)
    /// </summary>
    public static BitmapImage GetAppIconImage()
    {
        if (_cachedBitmapImage != null)
            return _cachedBitmapImage;
            
        using var bitmap = CreateVerticalBarChartBitmap(256);
        using var ms = new MemoryStream();
        bitmap.Save(ms, ImageFormat.Png);
        ms.Position = 0;
        
        _cachedBitmapImage = new BitmapImage();
        _cachedBitmapImage.BeginInit();
        _cachedBitmapImage.CacheOption = BitmapCacheOption.OnLoad;
        _cachedBitmapImage.StreamSource = ms;
        _cachedBitmapImage.EndInit();
        _cachedBitmapImage.Freeze();
        
        return _cachedBitmapImage;
    }
    
    /// <summary>
    /// Creates vertical bar chart icon like 📊 emoji - 3 thick bars
    /// </summary>
    private static Bitmap CreateVerticalBarChartBitmap(int size)
    {
        var bitmap = new Bitmap(size, size, PixelFormat.Format32bppArgb);
        using var graphics = Graphics.FromImage(bitmap);
        
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
        graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
        graphics.Clear(Color.Transparent);
        
        var scale = size / 256f;
        var padding = (int)(24 * scale);
        var barWidth = (int)(64 * scale);  // Thicker bars
        var barSpacing = (int)(16 * scale);
        var cornerRadius = (int)(10 * scale);
        
        // Define bar heights - 3 bars like classic chart icon
        var availableHeight = size - padding * 2;
        var barHeights = new[] { 0.5f, 1.0f, 0.7f }; // 3 bars: medium, tall, medium-tall
        
        // Colors - Darker, fuller Catppuccin Mocha palette
        var colors = new[]
        {
            Color.FromArgb(203, 69, 108), // Darker Red/Pink
            Color.FromArgb(116, 199, 113), // Darker Green  
            Color.FromArgb(87, 128, 200), // Darker Blue
        };
        
        // Calculate starting X to center the 3 bars
        var totalWidth = barWidth * 3 + barSpacing * 2;
        var startX = (size - totalWidth) / 2;
        var baseY = size - padding;
        
        // Draw each vertical bar
        for (int i = 0; i < 3; i++)
        {
            var barHeight = (int)(availableHeight * barHeights[i]);
            var x = startX + i * (barWidth + barSpacing);
            var y = baseY - barHeight;
            
            var barRect = new Rectangle(x, y, barWidth, barHeight);
            using var brush = new SolidBrush(colors[i]);
            using var path = CreateRoundedRectangle(barRect, cornerRadius);
            graphics.FillPath(brush, path);
        }
        
        return bitmap;
    }
    
    /// <summary>
    /// Creates the old horizontal bar style (kept for reference)
    /// </summary>
    private static Bitmap CreateAppBitmap(int size)
    {
        var bitmap = new Bitmap(size, size, PixelFormat.Format32bppArgb);
        using var graphics = Graphics.FromImage(bitmap);
        
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
        graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
        
        var scale = size / 256f;
        
        // Background - dark rounded square
        var bgColor = Color.FromArgb(30, 30, 46); // #1E1E2E
        using var bgBrush = new SolidBrush(bgColor);
        
        // Draw rounded rectangle background
        var bgRect = new Rectangle((int)(8 * scale), (int)(8 * scale), (int)(240 * scale), (int)(240 * scale));
        using var bgPath = CreateRoundedRectangle(bgRect, (int)(32 * scale));
        graphics.FillPath(bgBrush, bgPath);
        
        // Draw three horizontal bars
        var barHeight = (int)(40 * scale);
        var barSpacing = (int)(20 * scale);
        var startY = (int)(58 * scale);
        var barX = (int)(40 * scale);
        var barWidth = (int)(176 * scale);
        
        // Top bar - Green (download indicator)
        var greenColor = Color.FromArgb(166, 227, 161); // #A6E3A1
        using var greenBrush = new SolidBrush(greenColor);
        var greenRect = new Rectangle(barX, startY, barWidth, barHeight);
        using var greenPath = CreateRoundedRectangle(greenRect, (int)(8 * scale));
        graphics.FillPath(greenBrush, greenPath);
        
        // Middle bar - gradient from green to red
        var middleY = startY + barHeight + barSpacing;
        var middleRect = new Rectangle(barX, middleY, barWidth, barHeight);
        using var gradientBrush = new LinearGradientBrush(
            middleRect, 
            greenColor, 
            Color.FromArgb(243, 139, 168), // #F38BA8 red
            LinearGradientMode.Horizontal);
        using var middlePath = CreateRoundedRectangle(middleRect, (int)(8 * scale));
        graphics.FillPath(gradientBrush, middlePath);
        
        // Bottom bar - Red (upload indicator)
        var redColor = Color.FromArgb(243, 139, 168); // #F38BA8
        using var redBrush = new SolidBrush(redColor);
        var redRect = new Rectangle(barX, middleY + barHeight + barSpacing, barWidth, barHeight);
        using var redPath = CreateRoundedRectangle(redRect, (int)(8 * scale));
        graphics.FillPath(redBrush, redPath);
        
        // Add small arrows to indicate direction
        // Down arrow on green bar
        DrawArrow(graphics, barX + (int)(20 * scale), startY + barHeight / 2, true, Color.White, scale);
        
        // Up arrow on red bar
        DrawArrow(graphics, barX + barWidth - (int)(30 * scale), middleY + barHeight + barSpacing + barHeight / 2, false, Color.White, scale);
        
        return bitmap;
    }

    public static void GenerateAppIcon(string outputPath)
    {
        // Create a 256x256 bitmap for high quality
        using var bitmap = new Bitmap(256, 256);
        using var graphics = Graphics.FromImage(bitmap);
        
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
        
        // Background - dark rounded square
        var bgColor = Color.FromArgb(30, 30, 46); // #1E1E2E
        using var bgBrush = new SolidBrush(bgColor);
        
        // Draw rounded rectangle background
        var bgRect = new Rectangle(8, 8, 240, 240);
        using var bgPath = CreateRoundedRectangle(bgRect, 32);
        graphics.FillPath(bgBrush, bgPath);
        
        // Draw three horizontal bars
        var barHeight = 40;
        var barSpacing = 20;
        var startY = 58;
        var barX = 40;
        var barWidth = 176;
        
        // Top bar - Green (download indicator)
        var greenColor = Color.FromArgb(166, 227, 161); // #A6E3A1
        using var greenBrush = new SolidBrush(greenColor);
        var greenRect = new Rectangle(barX, startY, barWidth, barHeight);
        using var greenPath = CreateRoundedRectangle(greenRect, 8);
        graphics.FillPath(greenBrush, greenPath);
        
        // Middle bar - gradient from green to red
        var middleY = startY + barHeight + barSpacing;
        var middleRect = new Rectangle(barX, middleY, barWidth, barHeight);
        using var gradientBrush = new LinearGradientBrush(
            middleRect, 
            greenColor, 
            Color.FromArgb(243, 139, 168), // #F38BA8 red
            LinearGradientMode.Horizontal);
        using var middlePath = CreateRoundedRectangle(middleRect, 8);
        graphics.FillPath(gradientBrush, middlePath);
        
        // Bottom bar - Red (upload indicator)
        var redColor = Color.FromArgb(243, 139, 168); // #F38BA8
        using var redBrush = new SolidBrush(redColor);
        var redRect = new Rectangle(barX, middleY + barHeight + barSpacing, barWidth, barHeight);
        using var redPath = CreateRoundedRectangle(redRect, 8);
        graphics.FillPath(redBrush, redPath);
        
        // Add small arrows to indicate direction
        // Down arrow on green bar
        DrawArrow(graphics, barX + 20, startY + barHeight / 2, true, Color.White);
        
        // Up arrow on red bar
        DrawArrow(graphics, barX + barWidth - 30, middleY + barHeight + barSpacing + barHeight / 2, false, Color.White);
        
        // Save as ICO
        SaveAsIcon(bitmap, outputPath);
    }
    
    private static void DrawArrow(Graphics g, int x, int y, bool down, Color color, float scale = 1f)
    {
        using var pen = new Pen(color, 4 * scale);
        pen.StartCap = LineCap.Round;
        pen.EndCap = LineCap.Round;
        
        var length = (int)(10 * scale);
        var headSize = (int)(8 * scale);
        
        if (down)
        {
            // Down arrow ↓
            g.DrawLine(pen, x, y - length, x, y + length);
            g.DrawLine(pen, x - headSize, y + length - (int)(8 * scale), x, y + length);
            g.DrawLine(pen, x + headSize, y + length - (int)(8 * scale), x, y + length);
        }
        else
        {
            // Up arrow ↑
            g.DrawLine(pen, x, y + length, x, y - length);
            g.DrawLine(pen, x - headSize, y - length + (int)(8 * scale), x, y - length);
            g.DrawLine(pen, x + headSize, y - length + (int)(8 * scale), x, y - length);
        }
    }
    
    private static GraphicsPath CreateRoundedRectangle(Rectangle bounds, int radius)
    {
        var path = new GraphicsPath();
        var diameter = radius * 2;
        var arc = new Rectangle(bounds.Location, new Size(diameter, diameter));
        
        // Top left arc
        path.AddArc(arc, 180, 90);
        
        // Top right arc
        arc.X = bounds.Right - diameter;
        path.AddArc(arc, 270, 90);
        
        // Bottom right arc
        arc.Y = bounds.Bottom - diameter;
        path.AddArc(arc, 0, 90);
        
        // Bottom left arc
        arc.X = bounds.Left;
        path.AddArc(arc, 90, 90);
        
        path.CloseFigure();
        return path;
    }
    
    private static void SaveAsIcon(Bitmap bitmap, string path)
    {
        // Create multiple sizes for ICO
        var sizes = new[] { 16, 32, 48, 64, 128, 256 };
        
        using var ms = new MemoryStream();
        using var writer = new BinaryWriter(ms);
        
        // ICO header
        writer.Write((short)0);      // Reserved
        writer.Write((short)1);      // Type: 1 = ICO
        writer.Write((short)sizes.Length); // Number of images
        
        var imageDataOffset = 6 + (sizes.Length * 16); // Header + directory entries
        var imageData = new List<byte[]>();
        
        // Write directory entries
        foreach (var size in sizes)
        {
            using var resized = new Bitmap(bitmap, new Size(size, size));
            using var pngStream = new MemoryStream();
            resized.Save(pngStream, ImageFormat.Png);
            var pngBytes = pngStream.ToArray();
            imageData.Add(pngBytes);
            
            writer.Write((byte)(size == 256 ? 0 : size)); // Width (0 means 256)
            writer.Write((byte)(size == 256 ? 0 : size)); // Height
            writer.Write((byte)0);   // Color palette
            writer.Write((byte)0);   // Reserved
            writer.Write((short)1);  // Color planes
            writer.Write((short)32); // Bits per pixel
            writer.Write(pngBytes.Length); // Size of image data
            writer.Write(imageDataOffset); // Offset to image data
            
            imageDataOffset += pngBytes.Length;
        }
        
        // Write image data
        foreach (var data in imageData)
        {
            writer.Write(data);
        }
        
        // Create directory if needed
        var dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);
            
        File.WriteAllBytes(path, ms.ToArray());
    }
}