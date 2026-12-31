using System.Threading.RateLimiting;

namespace Studio.Gateway.Features.Marketing;

/// <summary>
/// A file is whole in memory until it is saved, so one person can send only a few at once. Only people from marketing get this
/// far, and with it the memory that they can take has an end.
/// </summary>
internal sealed class UploadLimit : IDisposable
{
    private const int AtOnce = 3;

    private readonly PartitionedRateLimiter<Guid> _places = PartitionedRateLimiter.Create<Guid, Guid>(person =>
        RateLimitPartition.GetConcurrencyLimiter(person, _ => new ConcurrencyLimiterOptions
        {
            PermitLimit = AtOnce,
            QueueLimit = 0,
        })
    );

    /// <summary>Give it back by disposing it. Look whether it was acquired.</summary>
    public RateLimitLease Take(Guid person) => _places.AttemptAcquire(person);

    public void Dispose() => _places.Dispose();
}
