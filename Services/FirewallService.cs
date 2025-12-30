using System.Diagnostics;
using Domain;

namespace Services;

/// <summary>
/// Windows Firewall management service using netsh commands
/// </summary>
public class FirewallService : IFirewallService
{
    private const string RulePrefix = "DataWatchPro_Block_";
    
    /// <summary>
    /// Block network access for a specific process
    /// </summary>
    public async Task<bool> BlockProcessAsync(string processPath, string ruleName)
    {
        if (string.IsNullOrEmpty(processPath))
            return false;
            
        var fullRuleName = RulePrefix + ruleName;
        
        // First remove any existing rule with this name
        await UnblockProcessAsync(ruleName);
        
        // Create inbound and outbound rules to block the process
        var inboundResult = await RunNetshCommandAsync(
            $"advfirewall firewall add rule name=\"{fullRuleName}_In\" dir=in action=block program=\"{processPath}\" enable=yes");
        
        var outboundResult = await RunNetshCommandAsync(
            $"advfirewall firewall add rule name=\"{fullRuleName}_Out\" dir=out action=block program=\"{processPath}\" enable=yes");
        
        return inboundResult && outboundResult;
    }
    
    /// <summary>
    /// Unblock a previously blocked process
    /// </summary>
    public async Task<bool> UnblockProcessAsync(string ruleName)
    {
        var fullRuleName = RulePrefix + ruleName;
        
        var inboundResult = await RunNetshCommandAsync(
            $"advfirewall firewall delete rule name=\"{fullRuleName}_In\"");
        
        var outboundResult = await RunNetshCommandAsync(
            $"advfirewall firewall delete rule name=\"{fullRuleName}_Out\"");
        
        // Return true even if rules didn't exist
        return true;
    }
    
    /// <summary>
    /// Check if a rule exists
    /// </summary>
    public async Task<bool> RuleExistsAsync(string ruleName)
    {
        var fullRuleName = RulePrefix + ruleName;
        var output = await RunNetshCommandWithOutputAsync(
            $"advfirewall firewall show rule name=\"{fullRuleName}_In\"");
        
        return !string.IsNullOrEmpty(output) && !output.Contains("No rules match");
    }
    
    /// <summary>
    /// Get all DataWatch-created rules
    /// </summary>
    public async Task<IEnumerable<string>> GetManagedRulesAsync()
    {
        var output = await RunNetshCommandWithOutputAsync(
            "advfirewall firewall show rule name=all");
        
        var rules = new List<string>();
        if (string.IsNullOrEmpty(output))
            return rules;
        
        var lines = output.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        foreach (var line in lines)
        {
            if (line.StartsWith("Rule Name:", StringComparison.OrdinalIgnoreCase))
            {
                var ruleName = line.Substring("Rule Name:".Length).Trim();
                if (ruleName.StartsWith(RulePrefix))
                {
                    // Extract the base name without _In or _Out suffix
                    var baseName = ruleName
                        .Replace(RulePrefix, "")
                        .Replace("_In", "")
                        .Replace("_Out", "");
                    
                    if (!rules.Contains(baseName))
                        rules.Add(baseName);
                }
            }
        }
        
        return rules;
    }
    
    private async Task<bool> RunNetshCommandAsync(string arguments)
    {
        try
        {
            var startInfo = new ProcessStartInfo
            {
                FileName = "netsh",
                Arguments = arguments,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
                Verb = "runas" // Request admin elevation
            };
            
            using var process = new Process { StartInfo = startInfo };
            process.Start();
            await process.WaitForExitAsync();
            
            return process.ExitCode == 0;
        }
        catch
        {
            return false;
        }
    }
    
    private async Task<string> RunNetshCommandWithOutputAsync(string arguments)
    {
        try
        {
            var startInfo = new ProcessStartInfo
            {
                FileName = "netsh",
                Arguments = arguments,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };
            
            using var process = new Process { StartInfo = startInfo };
            process.Start();
            var output = await process.StandardOutput.ReadToEndAsync();
            await process.WaitForExitAsync();
            
            return output;
        }
        catch
        {
            return string.Empty;
        }
    }
}
