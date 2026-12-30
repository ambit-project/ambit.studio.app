using Npgsql;

namespace Studio.Jobs.Worker.Tasks;

/// <summary>Does one kind of task. The same task may come again after a failure, so it must not matter that a part was already done.</summary>
public interface ITaskHandler
{
    /// <summary>The code from <c>jobs.task_kinds</c>.</summary>
    string Kind { get; }

    /// <summary>
    /// The slow part, without a transaction. What it returns is written together with the end of the task, on behalf of the
    /// person who ordered it.
    /// </summary>
    Task<SaveResult> RunAsync(StartedTask task, CancellationToken cancellationToken);
}

public delegate Task SaveResult(NpgsqlConnection connection, CancellationToken cancellationToken);
