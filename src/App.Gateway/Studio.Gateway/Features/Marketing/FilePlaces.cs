using System.Threading.RateLimiting;

namespace Studio.Gateway.Features.Marketing;

/// <summary>
/// How many files one person can send and get at once. A file that is sent is whole in memory until it is saved, and a slow
/// download keeps a place that others need too.
/// </summary>
internal sealed class FilePlaces : IDisposable
{
    private readonly PartitionedRateLimiter<Guid> _uploads = Limit(3);

    /// <summary>As many as a browser opens to one address, so an ordinary person never notices.</summary>
    private readonly PartitionedRateLimiter<Guid> _downloads = Limit(6);

    /// <summary>Give it back by disposing it. Look whether it was acquired.</summary>
    public RateLimitLease TakeUpload(Guid person) => _uploads.AttemptAcquire(person);

    /// <inheritdoc cref="TakeUpload" />
    public RateLimitLease TakeDownload(Guid person) => _downloads.AttemptAcquire(person);

    public void Dispose()
    {
        _uploads.Dispose();
        _downloads.Dispose();
    }

    private static PartitionedRateLimiter<Guid> Limit(int atOnce) =>
        PartitionedRateLimiter.Create<Guid, Guid>(person =>
            RateLimitPartition.GetConcurrencyLimiter(person, _ => new ConcurrencyLimiterOptions
            {
                PermitLimit = atOnce,
                QueueLimit = 0,
            })
        );
}
