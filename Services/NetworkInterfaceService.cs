using System.Net.NetworkInformation;
using Domain;

namespace Services;

/// <summary>
/// Service for querying network interfaces
/// </summary>
public class NetworkInterfaceService
{
    /// <summary>
    /// Get all available network interfaces
    /// </summary>
    public IEnumerable<NetworkInterfaceInfo> GetAllInterfaces()
    {
        var interfaces = NetworkInterface.GetAllNetworkInterfaces();
        
        foreach (var iface in interfaces)
        {
            // Skip loopback and tunnel interfaces
            if (iface.NetworkInterfaceType == NetworkInterfaceType.Loopback ||
                iface.NetworkInterfaceType == NetworkInterfaceType.Tunnel)
                continue;
            
            var stats = iface.GetIPv4Statistics();
            
            yield return new NetworkInterfaceInfo(
                iface.Id,
                iface.Name,
                iface.Description,
                stats.BytesReceived,
                stats.BytesSent,
                iface.OperationalStatus == OperationalStatus.Up);
        }
    }
    
    /// <summary>
    /// Get the current interface statistics
    /// </summary>
    public NetworkInterfaceInfo? GetInterface(string id)
    {
        try
        {
            var iface = NetworkInterface.GetAllNetworkInterfaces()
                .FirstOrDefault(i => i.Id == id);
            
            if (iface == null)
                return null;
            
            var stats = iface.GetIPv4Statistics();
            
            return new NetworkInterfaceInfo(
                iface.Id,
                iface.Name,
                iface.Description,
                stats.BytesReceived,
                stats.BytesSent,
                iface.OperationalStatus == OperationalStatus.Up);
        }
        catch
        {
            return null;
        }
    }
    
    /// <summary>
    /// Get the primary (most likely used) network interface
    /// </summary>
    public NetworkInterfaceInfo? GetPrimaryInterface()
    {
        var interfaces = NetworkInterface.GetAllNetworkInterfaces()
            .Where(i => i.OperationalStatus == OperationalStatus.Up &&
                       i.NetworkInterfaceType != NetworkInterfaceType.Loopback &&
                       i.NetworkInterfaceType != NetworkInterfaceType.Tunnel)
            .OrderByDescending(i => i.Speed);
        
        var primary = interfaces.FirstOrDefault();
        if (primary == null)
            return null;
        
        var stats = primary.GetIPv4Statistics();
        
        return new NetworkInterfaceInfo(
            primary.Id,
            primary.Name,
            primary.Description,
            stats.BytesReceived,
            stats.BytesSent,
            true);
    }
}
