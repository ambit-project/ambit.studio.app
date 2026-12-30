using Npgsql;
using Studio.Jobs.Worker.Tasks;

namespace Studio.Jobs.Worker.Messaging;

/// <summary>
/// Gives waiting tasks to RabbitMQ, and marks each only after RabbitMQ has confirmed it. A failure in between sends it again, and
/// the second message starts nothing.
/// </summary>
internal sealed partial class Relay(TaskStore store, MessagePublisher publisher, ILogger<Relay> logger)
    : BackgroundService
{
    private const int Portion = 20;

    private static readonly TimeSpan Pause = TimeSpan.FromSeconds(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Pause);
        do
        {
            try
            {
                while (await SendAsync(stoppingToken)) { }
            }
            catch (Exception exception) when (exception is NpgsqlException or NotSentException)
            {
                // The tasks stay in the database, and an attempt is counted only when the worker starts it.
                LogNotSent(exception);
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    /// <summary>One portion. Says whether there may be more.</summary>
    private async Task<bool> SendAsync(CancellationToken cancellationToken)
    {
        var tasks = await store.TakeAsync(Portion, cancellationToken);
        foreach (var task in tasks)
        {
            await publisher.PublishAsync(task.Queue, new RunTask(task.TaskId, task.Attempt), cancellationToken);
            await store.MarkPublishedAsync(task, cancellationToken);
        }
        return tasks.Count == Portion;
    }

    [LoggerMessage(LogLevel.Warning, "Tasks were not given to RabbitMQ, trying again soon")]
    private partial void LogNotSent(Exception exception);
}
