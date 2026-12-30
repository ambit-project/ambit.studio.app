using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace App.SqlContract.Loading;

/// <summary>
/// Loads the contract before the first request. Without the database the service starts anyway and keeps trying, but a wrong
/// contract stops it, because waiting does not repair it.
/// </summary>
internal sealed partial class ContractLoader(ContractRegistry registry, ILogger<ContractLoader> logger)
    : BackgroundService
{
    private static readonly TimeSpan Pause = TimeSpan.FromSeconds(2);

    public override async Task StartAsync(CancellationToken cancellationToken)
    {
        await TryLoadAsync(cancellationToken);
        await base.StartAsync(cancellationToken);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Pause);
        try
        {
            while (!registry.Current.IsLoaded && await timer.WaitForNextTickAsync(stoppingToken))
            {
                await TryLoadAsync(stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // The service stops before the database has come.
        }
    }

    private async Task TryLoadAsync(CancellationToken cancellationToken)
    {
        try
        {
            await registry.ReloadAsync(cancellationToken);
        }
        catch (NpgsqlException error)
        {
            LogNoDatabase(error.Message);
        }
    }

    [LoggerMessage(LogLevel.Warning, "The SQL contract waits for the database: {Reason}")]
    private partial void LogNoDatabase(string reason);
}

/// <summary>A service without its contract has no API yet.</summary>
internal sealed class ContractCheck(ContractRegistry registry) : IHealthCheck
{
    public Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default
    ) =>
        Task.FromResult(
            registry.Current.IsLoaded
                ? HealthCheckResult.Healthy()
                : HealthCheckResult.Unhealthy("The SQL contract is not loaded.")
        );
}
