using Npgsql;

namespace Studio.Delivery.Api.Clients;

/// <summary>Keeps the clients here the same as in the CRM.</summary>
internal sealed partial class ClientCopy(ClientFeed feed, ILogger<ClientCopy> logger) : BackgroundService
{
    private static readonly TimeSpan Pause = TimeSpan.FromSeconds(2);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Pause);
        do
        {
            try
            {
                while (await feed.CopyAsync(stoppingToken)) { }
            }
            catch (NpgsqlException e)
            {
                // Nothing was taken, so the next time starts from the same place.
                LogFailed(e);
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    [LoggerMessage(LogLevel.Warning, "Clients were not copied from the CRM, trying again soon")]
    private partial void LogFailed(Exception exception);
}
