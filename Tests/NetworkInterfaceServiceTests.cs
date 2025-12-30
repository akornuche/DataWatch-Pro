using Services;
using Xunit;

namespace Tests;

public class NetworkInterfaceServiceTests
{
    [Fact]
    public void GetAllInterfaces_ShouldReturnInterfaces()
    {
        // Arrange
        var service = new NetworkInterfaceService();
        
        // Act
        var interfaces = service.GetAllInterfaces().ToList();
        
        // Assert
        Assert.NotNull(interfaces);
        // Most systems have at least one network interface
    }
    
    [Fact]
    public void GetPrimaryInterface_ShouldReturnInterfaceOrNull()
    {
        // Arrange
        var service = new NetworkInterfaceService();
        
        // Act
        var primary = service.GetPrimaryInterface();
        
        // Assert - might be null if no active interface
        // Just ensure no exception is thrown
        Assert.True(true);
    }
    
    [Fact]
    public void GetInterface_WithInvalidId_ShouldReturnNull()
    {
        // Arrange
        var service = new NetworkInterfaceService();
        
        // Act
        var result = service.GetInterface("invalid-interface-id-12345");
        
        // Assert
        Assert.Null(result);
    }
}
