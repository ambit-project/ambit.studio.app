using System.Diagnostics;
using App.Files;
using Npgsql;
using Studio.Jobs.Worker.Messaging;

namespace Studio.Jobs.Worker.Tasks;

/// <summary>One attempt from the beginning to the end. Whatever goes wrong is written down, and the database plans the next attempt.</summary>
public sealed partial class TaskRunner(TaskStore store, IEnumerable<ITaskHandler> handlers, ILogger<TaskRunner> logger)
{
    /// <summary>Shorter than the 3 minutes after which the database gives the task to somebody else.</summary>
    internal static readonly TimeSpan Limit = TimeSpan.FromMinutes(2);

    private readonly Dictionary<string, ITaskHandler> _handlers = handlers.ToDictionary(handler => handler.Kind);

    public async Task RunAsync(RunTask message, CancellationToken stoppingToken)
    {
        if (await store.StartAsync(message, stoppingToken) is not { } task)
        {
            LogNothingToDo(message.TaskId);
            return;
        }

        using var limit = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
        limit.CancelAfter(Limit);
        try
        {
            var save = await HandlerOf(task).RunAsync(task, limit.Token);
            await store.FinishAsync(task, save, limit.Token);
        }
        catch (Exception) when (stoppingToken.IsCancellationRequested)
        {
            // The database gives it to somebody else in a moment.
            LogInterrupted(message.TaskId, task.Kind);
        }
        catch (Exception exception)
        {
            var (code, description) = Describe(exception, limit.IsCancellationRequested);
            // Not the message of the error, which may quote somebody's data.
            LogFailed(message.TaskId, task.Kind, code, exception.GetType().Name, exception.StackTrace);
            Activity.Current?.SetStatus(ActivityStatusCode.Error, code);
            var isFinal = exception is TaskFailedException { IsFinal: true };
            await store.FailAsync(task.RunId, code, description, isFinal, stoppingToken);
        }
    }

    private ITaskHandler HandlerOf(StartedTask task) =>
        _handlers.GetValueOrDefault(task.Kind)
        ?? throw new TaskFailedException("unknown_kind", "This version of the worker does not know this kind of task.");

    private static (string Code, string Description) Describe(Exception exception, bool isTooSlow) =>
        exception switch
        {
            TaskFailedException known => (known.Code, known.Message),
            FilesUnavailableException => ("files_unavailable", "The storage of files did not answer."),
            _ when isTooSlow => ("too_slow", $"It was not done in {Limit.TotalMinutes} minutes."),
            PostgresException refusal => ($"database_{refusal.SqlState}", "The database refused the result."),
            NpgsqlException => ("database_unavailable", "The database did not answer."),
            _ => ("unexpected", $"An error in the program: {exception.GetType().Name}."),
        };

    [LoggerMessage(LogLevel.Debug, "Task {TaskId} is already done or somebody else is doing it")]
    private partial void LogNothingToDo(Guid taskId);

    [LoggerMessage(
        LogLevel.Information,
        "Task {TaskId} of the kind {Kind} was interrupted, because the worker is stopping"
    )]
    private partial void LogInterrupted(Guid taskId, string kind);

    [LoggerMessage(LogLevel.Warning, "Task {TaskId} of the kind {Kind} failed with {Code}, {Error}\n{StackTrace}")]
    private partial void LogFailed(Guid taskId, string kind, string code, string error, string? stackTrace);
}
