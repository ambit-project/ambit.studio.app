using System.Net;
using System.Net.Sockets;

namespace Studio.Gateway.Limits;

/// <summary>What counts as one client in the limits.</summary>
internal static class ClientAddress
{
    /// <summary>One computer usually has a whole /64 network of IPv6 addresses, so they count together.</summary>
    public static IPAddress Counted(IPAddress? client)
    {
        if (client is null)
        {
            return IPAddress.None;
        }
        if (client.IsIPv4MappedToIPv6)
        {
            return client.MapToIPv4();
        }
        if (client.AddressFamily != AddressFamily.InterNetworkV6)
        {
            return client;
        }
        var network = client.GetAddressBytes();
        network.AsSpan(8).Clear();
        return new IPAddress(network);
    }
}
