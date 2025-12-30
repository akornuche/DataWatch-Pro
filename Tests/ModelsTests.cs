using Domain;
using Xunit;

namespace Tests;

public class ModelsTests
{
    [Fact]
    public void NetworkUsageSample_ShouldCreateCorrectly()
    {
        // Arrange & Act
        var sample = new NetworkUsageSample(
            DateTime.UtcNow,
            "chrome.exe",
            1024,
            512,
            1234);
        
        // Assert
        Assert.Equal("chrome.exe", sample.ProcessName);
        Assert.Equal(1024, sample.BytesReceived);
        Assert.Equal(512, sample.BytesSent);
        Assert.Equal(1234, sample.ProcessId);
    }
    
    [Fact]
    public void DailyUsageStats_ShouldCreateCorrectly()
    {
        // Arrange & Act
        var stats = new DailyUsageStats(
            "firefox.exe",
            DateTime.Today,
            1024 * 1024,
            512 * 1024);
        
        // Assert
        Assert.Equal("firefox.exe", stats.ProcessName);
        Assert.Equal(1024 * 1024, stats.TotalBytesReceived);
        Assert.Equal(512 * 1024, stats.TotalBytesSent);
    }
    
    [Fact]
    public void TopUserStats_TotalBytes_ShouldBeCorrect()
    {
        // Arrange & Act
        var stats = new TopUserStats(
            "edge.exe",
            1000,
            500,
            1500);
        
        // Assert
        Assert.Equal("edge.exe", stats.ProcessName);
        Assert.Equal(1500, stats.TotalBytes);
    }
    
    [Fact]
    public void HourlyUsageStats_ShouldCreateCorrectly()
    {
        // Arrange
        var hour = new DateTime(2024, 1, 1, 14, 0, 0);
        
        // Act
        var stats = new HourlyUsageStats(hour, 2048, 1024);
        
        // Assert
        Assert.Equal(14, stats.Hour.Hour);
        Assert.Equal(2048, stats.TotalBytesReceived);
        Assert.Equal(1024, stats.TotalBytesSent);
    }
    
    [Fact]
    public void WeeklyReport_ShouldContainTopUsers()
    {
        // Arrange
        var topUsers = new List<TopUserStats>
        {
            new("app1.exe", 1000, 500, 1500),
            new("app2.exe", 800, 400, 1200)
        };
        
        // Act
        var report = new WeeklyReport(
            DateTime.Today.AddDays(-7),
            DateTime.Today,
            5000,
            2500,
            topUsers,
            DateTime.Today);
        
        // Assert
        Assert.Equal(2, report.TopUsers.Count);
        Assert.Equal(5000, report.TotalBytesDownloaded);
        Assert.Equal(2500, report.TotalBytesUploaded);
    }
    
    [Fact]
    public void NetworkInterfaceInfo_ShouldIndicateStatus()
    {
        // Arrange & Act
        var activeInterface = new NetworkInterfaceInfo(
            "id1", "Ethernet", "Intel NIC", 1000, 500, true);
        var inactiveInterface = new NetworkInterfaceInfo(
            "id2", "Wi-Fi", "Wireless Adapter", 0, 0, false);
        
        // Assert
        Assert.True(activeInterface.IsUp);
        Assert.False(inactiveInterface.IsUp);
    }
}
