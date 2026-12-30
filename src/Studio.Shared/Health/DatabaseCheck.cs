using Microsoft.Extensions.Diagnostics.HealthChecks;
using Npgsql;

namespace Studio.Shared.Health;

/// <summary>Ready means that the service can reach the database.</summary>
internal sealed class DatabaseCheck(NpgsqlDataSource db) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default
    )
    {
        await using var command = db.CreateCommand("select 1");
        command.CommandTimeout = 2;
        await command.ExecuteScalarAsync(cancellationToken);
        return HealthCheckResult.Healthy();
    }
}
