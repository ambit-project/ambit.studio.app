using Npgsql;

namespace Studio.Jobs.Tests.Support;

/// <summary>Tasks of one test, seen by the administrator of the database. Tests share the database.</summary>
public sealed class Tasks : IAsyncDisposable
{
    public const string Documents = "test_document";
    public const string Mail = "test_mail";
    public const string Unknown = "test_unknown";

    private Tasks(NpgsqlConnection admin, Guid actor)
    {
        Admin = admin;
        Actor = actor;
    }

    public NpgsqlConnection Admin { get; }

    public Guid Actor { get; }

    public static async Task<Tasks> StartAsync(TestDatabase database)
    {
        var admin = await database.OpenAsync("postgres");
        var actor = Guid.CreateVersion7();
        await admin.ActAsAsync(actor);
        await admin.ExecuteAsync(
            """
            insert into jobs.task_kinds (code, name, queue) values
                (@Documents, 'Document', 'studio.documents'), (@Mail, 'Mail', 'studio.mail'),
                (@Unknown, 'Unknown', 'studio.documents')
            on conflict do nothing;
            -- Without a unique key, so that a result written twice is seen.
            create schema if not exists testing;
            create table if not exists testing.results (subject_id uuid not null, actor_id uuid not null);
            grant usage on schema testing to app;
            grant insert on testing.results to app
            """,
            new
            {
                Documents,
                Mail,
                Unknown,
            }
        );
        return new Tasks(admin, actor);
    }

    public ValueTask DisposeAsync() => Admin.DisposeAsync();

    /// <summary>As a procedure of another area does.</summary>
    public Task<Guid> OrderAsync(string kind = Documents) =>
        Admin.OneAsync<Guid>("select jobs.task_enqueue(@kind, uuidv7())", new { kind });

    /// <summary>The time goes by: the pause is over, or whoever had the task is late.</summary>
    public Task SkipWaitingAsync(Guid task) =>
        Admin.ExecuteAsync(
            "update jobs.tasks set send_at = now(), due_at = least(due_at, now()) where id = @task",
            new { task }
        );

    /// <summary>The status and the number of attempts.</summary>
    public Task<string> StateAsync(Guid task) =>
        Admin.OneAsync<string>("select status || ' ' || attempts from jobs.tasks where id = @task", new { task });

    /// <summary>What each attempt ended with.</summary>
    public Task<List<string>> RunsAsync(Guid task) =>
        Admin.RowsAsync<string>(
            """
            select case when finished_at is null then 'open' else coalesce(error_code, 'done') end
            from jobs.task_runs where task_id = @task order by attempt
            """,
            new { task }
        );

    /// <summary>How many times its result was written, on behalf of the person who ordered it.</summary>
    public Task<long> ResultsAsync(Guid task) =>
        Admin.OneAsync<long>(
            """
            select count(*) from testing.results r join jobs.tasks t on t.subject_id = r.subject_id and t.actor_id = r.actor_id
            where t.id = @task
            """,
            new { task }
        );

    public Task UntilAsync(Guid task, string state) => UntilAsync(async () => await StateAsync(task) == state);

    public static async Task UntilAsync(Func<Task<bool>> isTrue)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        limit.CancelAfter(TimeSpan.FromSeconds(40));
        while (!await isTrue())
        {
            await Task.Delay(50, limit.Token);
        }
    }
}
