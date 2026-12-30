using Dapper;
using Npgsql;
using Studio.Jobs.Worker.Messaging;
using Studio.Shared.Database;

namespace Studio.Jobs.Worker.Tasks;

/// <summary>The state of tasks. It is only in the database, and each step is a short transaction of its own.</summary>
public sealed class TaskStore(NpgsqlDataSource db)
{
    public sealed record TaskToSend(Guid TaskId, int Attempt, string Queue);

    /// <summary>Nobody else gets them for a moment, so they have to be sent now.</summary>
    public async Task<List<TaskToSend>> TakeAsync(int limit, CancellationToken cancellationToken)
    {
        await using var connection = await db.OpenConnectionAsync(cancellationToken);
        var tasks = await connection.QueryAsync<TaskToSend>(
            new CommandDefinition(
                "select task_id, attempt, queue from jobs_internal.tasks_take(@limit)",
                new { limit },
                cancellationToken: cancellationToken
            )
        );
        return tasks.AsList();
    }

    public Task MarkPublishedAsync(TaskToSend task, CancellationToken cancellationToken) =>
        ExecuteAsync(
            "call jobs_internal.task_published(@TaskId, @Attempt)",
            new { task.TaskId, task.Attempt },
            cancellationToken
        );

    /// <summary>Null when there is nothing to do, e.g. because the same message has come again.</summary>
    public async Task<StartedTask?> StartAsync(RunTask message, CancellationToken cancellationToken)
    {
        await using var connection = await db.OpenConnectionAsync(cancellationToken);
        return await connection.QuerySingleOrDefaultAsync<StartedTask>(
            new CommandDefinition(
                "select run_id, kind, subject_id, actor_id from jobs_internal.task_start(@TaskId, @Attempt)",
                new { message.TaskId, message.Attempt },
                cancellationToken: cancellationToken
            )
        );
    }

    /// <summary>The end and the result are saved together. An attempt that was already given up is refused.</summary>
    public Task FinishAsync(StartedTask task, SaveResult save, CancellationToken cancellationToken) =>
        db.RunAsAsync(
            task.ActorId,
            async connection =>
            {
                await connection.ExecuteAsync(
                    new CommandDefinition(
                        "call jobs_internal.task_finish(@RunId)",
                        new { task.RunId },
                        cancellationToken: cancellationToken
                    )
                );
                await save(connection, cancellationToken);
                return true;
            },
            cancellationToken
        );

    public Task FailAsync(
        Guid runId,
        string code,
        string description,
        bool isFinal,
        CancellationToken cancellationToken
    ) =>
        ExecuteAsync(
            "call jobs_internal.task_fail(@runId, @code, @description, @isFinal)",
            new
            {
                runId,
                code,
                description,
                isFinal,
            },
            cancellationToken
        );

    /// <summary>How long the oldest task has been waiting for RabbitMQ.</summary>
    public async Task<TimeSpan> WaitingAsync(CancellationToken cancellationToken)
    {
        await using var connection = await db.OpenConnectionAsync(cancellationToken);
        return TimeSpan.FromSeconds(
            await connection.ExecuteScalarAsync<double>(
                new CommandDefinition(
                    "select jobs_internal.tasks_waiting()",
                    commandTimeout: 2,
                    cancellationToken: cancellationToken
                )
            )
        );
    }

    private async Task ExecuteAsync(string sql, object parameters, CancellationToken cancellationToken)
    {
        await using var connection = await db.OpenConnectionAsync(cancellationToken);
        await connection.ExecuteAsync(new CommandDefinition(sql, parameters, cancellationToken: cancellationToken));
    }
}
