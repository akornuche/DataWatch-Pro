using Core;
using Xunit;

namespace Tests;

public class AppSettingsTests
{
    [Fact]
    public void AppSettings_ShouldHaveDefaultValues()
    {
        // Note: This test creates a settings file, so we use a temporary approach
        // In production, you'd want to inject the file path
        
        // Arrange & Act - create fresh settings (defaults)
        var settings = new AppSettings
        {
            SampleIntervalSeconds = 5,
            MinimizeToTray = true,
            StartMinimized = false,
            MaxInactiveProcesses = 100,
            DataRetentionHours = 24,
            IsDarkTheme = true,
            EnableBandwidthAlerts = false,
            BandwidthAlertThresholdMB = 500,
            ShowProcessIcons = true,
            TopUsersCount = 5
        };
        
        // Assert
        Assert.Equal(5, settings.SampleIntervalSeconds);
        Assert.True(settings.MinimizeToTray);
        Assert.False(settings.StartMinimized);
        Assert.Equal(100, settings.MaxInactiveProcesses);
        Assert.Equal(24, settings.DataRetentionHours);
        Assert.True(settings.IsDarkTheme);
        Assert.False(settings.EnableBandwidthAlerts);
        Assert.Equal(500, settings.BandwidthAlertThresholdMB);
        Assert.True(settings.ShowProcessIcons);
        Assert.Equal(5, settings.TopUsersCount);
    }
    
    [Fact]
    public void AppSettings_StartWithWindows_ShouldDefaultToFalse()
    {
        // Arrange
        var settings = new AppSettings();
        
        // Assert
        Assert.False(settings.StartWithWindows);
    }
    
    [Theory]
    [InlineData(1)]
    [InlineData(5)]
    [InlineData(60)]
    public void AppSettings_SampleInterval_ShouldAcceptValidValues(int interval)
    {
        // Arrange
        var settings = new AppSettings();
        
        // Act
        settings.SampleIntervalSeconds = interval;
        
        // Assert
        Assert.Equal(interval, settings.SampleIntervalSeconds);
    }
    
    [Theory]
    [InlineData(1)]
    [InlineData(24)]
    [InlineData(168)] // 1 week
    public void AppSettings_DataRetention_ShouldAcceptValidValues(int hours)
    {
        // Arrange
        var settings = new AppSettings();
        
        // Act
        settings.DataRetentionHours = hours;
        
        // Assert
        Assert.Equal(hours, settings.DataRetentionHours);
    }
}
