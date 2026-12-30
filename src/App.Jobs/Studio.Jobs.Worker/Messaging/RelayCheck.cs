using Microsoft.Extensions.Diagnostics.HealthChecks;
using Studio.Jobs.Worker.Tasks;

namespace Studio.Jobs.Worker.Messaging;

/// <summary>Without RabbitMQ nothing is lost, only late. It is something to look at, and restarting the worker would not help.</summary>
internal sealed class RelayCheck(TaskStore store) : IHealthCheck
{
    private static readonly TimeSpan Limit = TimeSpan.FromMinutes(1);

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default
    )
    {
        var waiting = await store.WaitingAsync(cancellationToken);
        return waiting < Limit
            ? HealthCheckResult.Healthy()
            : HealthCheckResult.Degraded($"The oldest task has been waiting for RabbitMQ for {waiting:c}.");
    }
}
