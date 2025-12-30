using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LiveChartsCore;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using LiveChartsCore.Measure;
using SkiaSharp;
using Domain;

namespace UI.ViewModels;

public partial class ChartViewModel : ObservableObject
{
    private readonly IUsageRepository _repository;

    [ObservableProperty]
    private ISeries[] _dailyUsageSeries = Array.Empty<ISeries>();

    [ObservableProperty]
    private ISeries[] _appUsagePieSeries = Array.Empty<ISeries>();

    [ObservableProperty]
    private Axis[] _xAxes = Array.Empty<Axis>();

    [ObservableProperty]
    private Axis[] _yAxes = Array.Empty<Axis>();

    [ObservableProperty]
    private ObservableCollection<DailyUsageStats> _dailyStats = new();

    [ObservableProperty]
    private DateTime _startDate = DateTime.Today.AddDays(-7);

    [ObservableProperty]
    private DateTime _endDate = DateTime.Today;

    [ObservableProperty]
    private bool _isLoading;
    
    /// <summary>
    /// White paint for legend text on dark theme
    /// </summary>
    public SolidColorPaint LegendPaint { get; } = new SolidColorPaint(SKColors.White) { FontFamily = "Segoe UI" };

    public ChartViewModel(IUsageRepository repository)
    {
        _repository = repository;
        InitializeAxes();
        _ = LoadChartDataAsync();
    }

    private void InitializeAxes()
    {
        XAxes = new Axis[]
        {
            new Axis
            {
                Name = "Date",
                NamePaint = new SolidColorPaint(SKColors.Gray),
                LabelsPaint = new SolidColorPaint(SKColors.Gray),
                TextSize = 12,
                LabelsRotation = -45
            }
        };

        YAxes = new Axis[]
        {
            new Axis
            {
                Name = "Data (MB)",
                NamePaint = new SolidColorPaint(SKColors.Gray),
                LabelsPaint = new SolidColorPaint(SKColors.Gray),
                TextSize = 12,
                Labeler = value => $"{value:N0} MB"
            }
        };
    }

    [RelayCommand]
    public async Task LoadChartDataAsync()
    {
        IsLoading = true;
        try
        {
            var stats = await _repository.GetDailyStatsByAppAsync(StartDate, EndDate.AddDays(1));
            
            // Group by date and calculate totals for bar chart
            var dailyTotals = stats
                .GroupBy(s => s.Date.Date)
                .Select(g => new
                {
                    Date = g.Key,
                    Download = g.Sum(x => x.TotalBytesReceived) / (1024.0 * 1024.0), // Convert to MB
                    Upload = g.Sum(x => x.TotalBytesSent) / (1024.0 * 1024.0)
                })
                .OrderBy(x => x.Date)
                .ToList();

            var dates = dailyTotals.Select(d => d.Date.ToString("MMM dd")).ToArray();
            var downloads = dailyTotals.Select(d => d.Download).ToArray();
            var uploads = dailyTotals.Select(d => d.Upload).ToArray();

            DailyUsageSeries = new ISeries[]
            {
                new ColumnSeries<double>
                {
                    Name = "Download",
                    Values = downloads,
                    Fill = new SolidColorPaint(SKColor.Parse("#3B82F6")),
                    Stroke = null,
                    MaxBarWidth = 25
                },
                new ColumnSeries<double>
                {
                    Name = "Upload",
                    Values = uploads,
                    Fill = new SolidColorPaint(SKColor.Parse("#22C55E")),
                    Stroke = null,
                    MaxBarWidth = 25
                }
            };

            // Create Pie Chart data - top apps by total usage
            var appTotals = stats
                .GroupBy(s => s.ProcessName)
                .Select(g => new
                {
                    App = g.Key,
                    TotalBytes = g.Sum(x => x.TotalBytesReceived + x.TotalBytesSent)
                })
                .OrderByDescending(x => x.TotalBytes)
                .Take(8) // Top 8 apps
                .ToList();

            var pieColors = new[]
            {
                SKColor.Parse("#3B82F6"), // Blue
                SKColor.Parse("#22C55E"), // Green
                SKColor.Parse("#F59E0B"), // Amber
                SKColor.Parse("#EF4444"), // Red
                SKColor.Parse("#8B5CF6"), // Purple
                SKColor.Parse("#EC4899"), // Pink
                SKColor.Parse("#06B6D4"), // Cyan
                SKColor.Parse("#84CC16")  // Lime
            };

            AppUsagePieSeries = appTotals.Select((app, index) => new PieSeries<double>
            {
                Name = $"{app.App} ({app.TotalBytes / (1024.0 * 1024.0):N1} MB)", // Name shown in legend
                Values = new[] { app.TotalBytes / (1024.0 * 1024.0) }, // MB
                Fill = new SolidColorPaint(pieColors[index % pieColors.Length]),
                DataLabelsSize = 0, // No overlay labels
                DataLabelsPaint = null, // Remove labels from pie slices
                HoverPushout = 8,
                InnerRadius = 0, // Full pie, not donut
                OuterRadiusOffset = 0 // Use full available space
            } as ISeries).ToArray();

            XAxes = new Axis[]
            {
                new Axis
                {
                    Name = "Date",
                    NamePaint = new SolidColorPaint(SKColors.Gray),
                    LabelsPaint = new SolidColorPaint(SKColors.Gray),
                    TextSize = 12,
                    Labels = dates,
                    LabelsRotation = -45
                }
            };

            // Update daily stats for the data grid
            DailyStats.Clear();
            foreach (var stat in stats.OrderByDescending(s => s.Date))
            {
                DailyStats.Add(stat);
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error loading chart data: {ex.Message}");
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    public void SetDateRange(string range)
    {
        EndDate = DateTime.Today;
        StartDate = range switch
        {
            "7days" => DateTime.Today.AddDays(-7),
            "30days" => DateTime.Today.AddDays(-30),
            "90days" => DateTime.Today.AddDays(-90),
            _ => DateTime.Today.AddDays(-7)
        };
        _ = LoadChartDataAsync();
    }
}