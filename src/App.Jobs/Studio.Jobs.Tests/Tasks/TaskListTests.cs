using Npgsql;

namespace Studio.Jobs.Tests.Tasks;

/// <summary>What an administrator sees, and the button "Retry".</summary>
[Collection("jobs")]
public sealed class TaskListTests(TestDatabase database, TestBroker broker) : IAsyncLifetime
{
    /// <summary>A kind of this test only, so the numbers are known.</summary>
    private readonly string _kind = $"test_{Guid.NewGuid():N}"[..20];

    private Support.Tasks _tasks = null!;
    private NpgsqlConnection _worker = null!;
    private NpgsqlConnection _adam = null!;

    public async ValueTask InitializeAsync()
    {
        _tasks = await Support.Tasks.StartAsync(database);
        await _tasks.Admin.ExecuteAsync(
            "insert into jobs.task_kinds (code, name, queue) values (@kind, 'Counted', 'studio.documents')",
            new { kind = _kind }
        );
        _worker = await database.OpenAsync("app");
        _adam = await database.OpenAsync("app");
        await _adam.ActAsAsync((await database.AddPersonAsync(["admin"])).Id);
    }

    public async ValueTask DisposeAsync()
    {
        // Nobody does them, and a worker of another test would try.
        await _tasks.Admin.ExecuteAsync(
            "update jobs.tasks set status = 'done' where kind = @kind",
            new { kind = _kind }
        );
        await _worker.DisposeAsync();
        await _adam.DisposeAsync();
        await _tasks.DisposeAsync();
    }

    [Fact]
    public async Task AKindThatNobodyOrderedIsOnTheListWithZeros()
    {
        Assert.Equal("0 0 0 - - - - - -", await SeenAsync());
    }

    [Fact]
    public async Task TheNumbersAreOfTasksAndTheTimesOfAttemptsThatWorked()
    {
        // Two done, one of them at the second attempt, one given up, one waiting.
        await AttemptAsync(await _tasks.OrderAsync(_kind), 0, "2 days", 100);
        var repeated = await _tasks.OrderAsync(_kind);
        await AttemptAsync(repeated, 0, "26 hours", 9000, "Not now.");
        await AttemptAsync(repeated, 1, "25 hours", 300);
        await AttemptAsync(await _tasks.OrderAsync(_kind), 0, "24 hours", 7000, "Never.", isFinal: true);
        await _tasks.OrderAsync(_kind);

        // Between 100 and 300, 95% of the way is 290.
        Assert.Equal("2 1 1 now Never. 24 300 200 290", await SeenAsync());

        // A success a moment ago does not hide the error, and an old one is not in the average.
        await AttemptAsync(await _tasks.OrderAsync(_kind), 0, "8 days", 90_000);
        await AttemptAsync(await _tasks.OrderAsync(_kind), 0, "1 hour", 500);
        Assert.Equal("4 1 1 now Never. 24 500 300 480", await SeenAsync());
    }

    [Fact]
    public async Task ARetriedTaskStartsFromTheBeginning()
    {
        var task = await _tasks.OrderAsync(_kind);
        for (var attempt = 0; attempt < 5; attempt++)
        {
            await FailAsync(task, attempt);
        }
        Assert.Equal(
            ["Counted 5 It did not work."],
            await _adam.RowsAsync<string>(
                "select kind_name || ' ' || attempts || ' ' || error from jobs_app.failed_tasks where id = @task",
                new { task }
            )
        );

        await RetryAsync(task);

        Assert.Equal("waiting 5", await _tasks.StateAsync(task));
        Assert.Empty(
            await _adam.RowsAsync<Guid>("select id from jobs_app.failed_tasks where id = @task", new { task })
        );
        await AssertRetryRefusedAsync("U1961", task);

        await FailAsync(task, 5);
        Assert.Equal(
            30,
            await _tasks.Admin.OneAsync<decimal>(
                "select round(extract(epoch from send_at - now()) / 10) * 10 from jobs.tasks where id = @task",
                new { task }
            )
        );
        for (var attempt = 6; attempt < 10; attempt++)
        {
            await FailAsync(task, attempt);
        }
        Assert.Equal("failed 10", await _tasks.StateAsync(task));
    }

    [Fact]
    public async Task OnlyAFailedTaskCanBeTriedAgainAndOnlyWithThePermission()
    {
        await using var anna = await database.OpenAsync("app");
        await anna.ActAsAsync((await database.AddPersonAsync(["sales"])).Id);
        var task = await _tasks.OrderAsync(_kind);

        await AssertRetryRefusedAsync("U1961", task);
        await AssertRetryRefusedAsync("U1441", Guid.NewGuid());
        // Every procedure, so a new one cannot forget the question.
        var procedures = await anna.RowsAsync<string>(
            "select p.proname::text from pg_proc p where p.pronamespace = 'jobs_app'::regnamespace and p.prokind = 'p'"
        );
        Assert.Equal(["task_retry"], procedures);
        await anna.AssertRefusedAsync("U1300", "call jobs_app.task_retry(@task)", new { task });
        Assert.Equal("waiting 0", await _tasks.StateAsync(task));
    }

    [Fact]
    public async Task TheApiIsDescribedAndOnlyForAdministrators()
    {
        await using var worker = new TestWorker(database, broker);
        await ApiDescription.AssertUpToDateAsync(worker.Service, "jobs");

        using var adam = await ServiceClient.StartAsync(worker.Service, "jobs", database, "admin");
        await adam.AssertEverythingAnswersAsync(2);
        Assert.Equal(
            (404, "U1441"),
            ServiceClient.Refusal(await adam.PostAsync("task-retry", new { id = Guid.NewGuid() }))
        );
        foreach (var role in new[] { "sales", "sales_manager", "delivery", "accountant" })
        {
            using var other = await ServiceClient.StartAsync(worker.Service, "jobs", database, role);
            Assert.Equal(403, (await other.GetAsync("task-kinds")).Status);
        }
    }

    private Task RetryAsync(Guid task) => _adam.ExecuteAsync("call jobs_app.task_retry(@task)", new { task });

    private Task AssertRetryRefusedAsync(string code, Guid task) =>
        _adam.AssertRefusedAsync(code, "call jobs_app.task_retry(@task)", new { task });

    private Task<Guid> StartAsync(Guid task, int attempt) =>
        _worker.OneAsync<Guid>("select run_id from jobs_internal.task_start(@task, @attempt)", new { task, attempt });

    private async Task FailAsync(Guid task, int attempt) =>
        await _worker.ExecuteAsync(
            "call jobs_internal.task_fail(@run, 'test', 'It did not work.')",
            new { run = await StartAsync(task, attempt) }
        );

    /// <summary>One that ended so long ago, and took so many milliseconds.</summary>
    private async Task AttemptAsync(
        Guid task,
        int attempt,
        string ago,
        int milliseconds,
        string? error = null,
        bool isFinal = false
    )
    {
        var run = await StartAsync(task, attempt);
        await _worker.ExecuteAsync(
            error is null
                ? "call jobs_internal.task_finish(@run)"
                : "call jobs_internal.task_fail(@run, 'test', @error, @isFinal)",
            new
            {
                run,
                error,
                isFinal,
            }
        );
        await _tasks.Admin.ExecuteAsync(
            """
            update jobs.task_runs set finished_at = now() - @ago::interval,
                started_at = now() - @ago::interval - @milliseconds * interval '1 millisecond'
            where id = @run
            """,
            new
            {
                run,
                ago,
                milliseconds,
            }
        );
    }

    /// <summary>Done, failed, waiting and since when, the last error and how many hours ago, the last time, the average, 95%.</summary>
    private Task<string> SeenAsync() =>
        _adam.OneAsync<string>(
            """
            select concat_ws(' ', done_count, failed_count, waiting_count,
                             case when waiting_since > now() - interval '1 minute' then 'now' else coalesce(waiting_since::text, '-') end,
                             coalesce(last_error, '-'), coalesce(round(extract(epoch from now() - last_error_at) / 3600)::text, '-'),
                             coalesce(last_ms::text, '-'), coalesce(average_ms::text, '-'), coalesce(p95_ms::text, '-'))
            from jobs_app.task_kinds where code = @kind
            """,
            new { kind = _kind }
        );
}
