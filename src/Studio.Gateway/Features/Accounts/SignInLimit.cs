using System.Net;
using System.Net.Sockets;
using System.Threading.RateLimiting;

namespace Studio.Gateway.Features.Accounts;

/// <summary>
/// Counts failed sign-ins from one address. The pause after five wrong passwords protects one account, and this protects
/// against trying one password on many accounts. Kept in memory, so an attempt costs the database nothing.
/// </summary>
internal sealed class SignInLimit : IDisposable
{
    private const int Failures = 20;

    /// <summary>The window moves in such steps, so sooner nothing changes.</summary>
    public static readonly TimeSpan Step = TimeSpan.FromMinutes(1);

    private const int Steps = 15;

    private readonly PartitionedRateLimiter<IPAddress> _failures = PartitionedRateLimiter.Create<IPAddress, IPAddress>(
        client => RateLimitPartition.GetSlidingWindowLimiter(client, _ => new SlidingWindowRateLimiterOptions
            {
                PermitLimit = Failures,
                Window = Step * Steps,
                SegmentsPerWindow = Steps,
            })
    );

    /// <summary>
    /// Only asks. Attempts sent at once may all pass here before the first of them fails, so a few more than the limit are
    /// possible.
    /// </summary>
    public bool IsReached(IPAddress? client)
    {
        using var lease = _failures.AttemptAcquire(Counted(client), 0);
        return !lease.IsAcquired;
    }

    public void Failed(IPAddress? client) => _failures.AttemptAcquire(Counted(client)).Dispose();

    public void Dispose() => _failures.Dispose();

    /// <summary>One computer usually has a whole /64 network of IPv6 addresses, so they count together.</summary>
    private static IPAddress Counted(IPAddress? client)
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
