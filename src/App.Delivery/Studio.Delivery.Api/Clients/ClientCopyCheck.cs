using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Studio.Delivery.Api.Clients;

/// <summary>
/// A client who does not come from the CRM is a problem to look at, but not a reason to stop the service: projects of all the
/// others work.
/// </summary>
internal sealed class ClientCopyCheck(ClientFeed feed) : IHealthCheck
{
    private static readonly TimeSpan Limit = TimeSpan.FromMinutes(1);

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default
    )
    {
        var waiting = await feed.WaitingAsync(cancellationToken);
        return waiting < Limit
            ? HealthCheckResult.Healthy()
            : HealthCheckResult.Degraded($"The oldest change of a client has been waiting for {waiting:c}.");
    }
}
