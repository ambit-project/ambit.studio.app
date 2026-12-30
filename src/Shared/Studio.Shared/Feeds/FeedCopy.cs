using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace Studio.Shared.Feeds;

/// <summary>Keeps the copies the same as in the other services.</summary>
internal sealed partial class FeedCopy(IEnumerable<Feed> feeds, FeedReader reader, ILogger<FeedCopy> logger)
    : BackgroundService
{
    private static readonly TimeSpan Pause = TimeSpan.FromSeconds(2);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Pause);
        do
        {
            // In the order in which they were added, so what others point to can come first.
            foreach (var feed in feeds)
            {
                await CopyAllAsync(feed, stoppingToken);
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task CopyAllAsync(Feed feed, CancellationToken stoppingToken)
    {
        try
        {
            while (await reader.CopyAsync(feed, stoppingToken)) { }
        }
        catch (NpgsqlException e)
        {
            // Nothing was taken, so the next time starts from the same place. The other feeds go on.
            LogFailed(e, feed.Name);
        }
    }

    [LoggerMessage(LogLevel.Warning, "The feed of {Feed} was not copied, trying again soon")]
    private partial void LogFailed(Exception exception, string feed);
}
