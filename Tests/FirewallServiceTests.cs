using Services;
using Xunit;

namespace Tests;

public class FirewallServiceTests
{
    [Fact]
    public async Task RuleExists_WithNonExistentRule_ShouldReturnFalse()
    {
        // Arrange
        var service = new FirewallService();
        
        // Act
        var exists = await service.RuleExistsAsync("NonExistentRuleName12345");
        
        // Assert
        Assert.False(exists);
    }
    
    [Fact]
    public async Task GetManagedRules_ShouldReturnList()
    {
        // Arrange
        var service = new FirewallService();
        
        // Act
        var rules = await service.GetManagedRulesAsync();
        
        // Assert
        Assert.NotNull(rules);
        // Rules list should be empty or contain DataWatchPro rules
    }
    
    [Fact]
    public async Task UnblockProcess_WithNonExistentRule_ShouldReturnTrue()
    {
        // Arrange
        var service = new FirewallService();
        
        // Act - unblocking a non-existent rule should succeed
        var result = await service.UnblockProcessAsync("NonExistentProcess12345");
        
        // Assert
        Assert.True(result);
    }
}
