using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Studio.Shared.Feeds;

/// <summary>
/// Something that does not come from another service is a problem to look at, but not a reason to stop this one: everything
/// that is already here works.
/// </summary>
internal sealed class FeedCheck(Feed feed, FeedReader reader) : IHealthCheck
{
    private static readonly TimeSpan Limit = TimeSpan.FromMinutes(1);

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default
    )
    {
        var waiting = await reader.WaitingAsync(feed, cancellationToken);
        return waiting < Limit
            ? HealthCheckResult.Healthy()
            : HealthCheckResult.Degraded($"The oldest row of {feed.Name} has been waiting for {waiting:c}.");
    }
}
