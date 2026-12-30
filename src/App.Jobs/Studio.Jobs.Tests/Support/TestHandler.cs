using Studio.Jobs.Worker.Tasks;

namespace Studio.Jobs.Tests.Support;

/// <summary>A kind of task that exists only in tests. Each test says what doing it means.</summary>
public sealed class TestHandler(string kind, Func<StartedTask, CancellationToken, Task> work) : ITaskHandler
{
    public string Kind => kind;

    public async Task<SaveResult> RunAsync(StartedTask task, CancellationToken cancellationToken)
    {
        await work(task, cancellationToken);
        return async (connection, token) =>
        {
            await using var command = connection.CreateCommand();
            command.CommandText =
                "insert into testing.results (subject_id, actor_id) values (@subject, auth_internal.actor_id())";
            command.Parameters.AddWithValue("subject", task.SubjectId);
            await command.ExecuteNonQueryAsync(token);
        };
    }
}
