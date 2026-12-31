using Npgsql;

namespace Studio.Jobs.Tests.Tasks;

/// <summary>The rules in the database, without the worker and without RabbitMQ.</summary>
[Collection("jobs")]
public sealed class TaskStateTests(TestDatabase database) : IAsyncLifetime
{
    private Support.Tasks _tasks = null!;
    private NpgsqlConnection _worker = null!;

    public async ValueTask InitializeAsync()
    {
        _tasks = await Support.Tasks.StartAsync(database);
        _worker = await database.OpenAsync("app");
    }

    public async ValueTask DisposeAsync()
    {
        await _worker.DisposeAsync();
        await _tasks.DisposeAsync();
    }

    [Fact]
    public async Task ATaskExistsExactlyWhenItsOrderWasSaved()
    {
        await using (var transaction = await _tasks.Admin.BeginTransactionAsync(TestContext.Current.CancellationToken))
        {
            await _tasks.OrderAsync();
            await transaction.RollbackAsync(TestContext.Current.CancellationToken);
        }
        Assert.Equal(0, await CountAsync());

        await _tasks.OrderAsync();
        Assert.Equal(1, await CountAsync());

        Task<long> CountAsync() =>
            _tasks.Admin.OneAsync<long>(
                "select count(*) from jobs.tasks where actor_id = @actor",
                new { actor = _tasks.Actor }
            );
    }

    [Fact]
    public async Task AnOrderNeedsAKnownKindAndSomebodyWhoOrders()
    {
        await _tasks.Admin.AssertRefusedAsync("U0002", "select jobs.task_enqueue('nothing', uuidv7())");
        await _tasks.Admin.ExecuteAsync("select set_config('app.actor_id', '', false)");
        await _tasks.Admin.AssertRefusedAsync(
            "U0001",
            "select jobs.task_enqueue(@kind, uuidv7())",
            new { kind = Support.Tasks.Documents }
        );
        // Not even with somebody: only procedures of other areas may order.
        await _worker.AssertRefusedAsync(
            PostgresErrorCodes.InsufficientPrivilege,
            "select jobs.task_enqueue(@kind, uuidv7())",
            new { kind = Support.Tasks.Documents }
        );
    }

    [Fact]
    public async Task TwoRelaysNeverGetTheSame()
    {
        var token = TestContext.Current.CancellationToken;
        var task = await _tasks.OrderAsync();
        await using var other = await database.OpenAsync("app");

        await using (var first = await _worker.BeginTransactionAsync(token))
        {
            Assert.Contains($"{task} 0", await TakeAsync(_worker));
            // At the same time. It does not wait either.
            Assert.DoesNotContain($"{task} 0", await TakeAsync(other));
            await first.CommitAsync(token);
        }

        // And right after, before the first one has sent it.
        Assert.DoesNotContain($"{task} 0", await TakeAsync(other));
        // The first one has disappeared without sending it.
        await _tasks.SkipWaitingAsync(task);
        Assert.Contains($"{task} 0", await TakeAsync(other));
    }

    [Fact]
    public async Task AMessageStartsOnlyItsOwnAttempt()
    {
        var task = await _tasks.OrderAsync();
        var run = Assert.Single(await StartAsync(task, 0));
        Assert.Empty(await StartAsync(task, 0));

        await FailAsync(run);
        // The same message, late: during the pause, and with the next attempt already known.
        Assert.Empty(await StartAsync(task, 0));
        var second = Assert.Single(await StartAsync(task, 1));

        await _worker.ExecuteAsync("call jobs_internal.task_finish(@second)", new { second });
        Assert.Equal("done 2", await _tasks.StateAsync(task));
        Assert.Empty(await StartAsync(task, 2));
        Assert.Equal(["test", "done"], await _tasks.RunsAsync(task));
    }

    [Fact]
    public async Task PausesGrowAndAfterTheLastAttemptItStaysAsFailed()
    {
        var task = await _tasks.OrderAsync();
        List<string> pauses = [];
        for (var attempt = 0; attempt < 5; attempt++)
        {
            await FailAsync(Assert.Single(await StartAsync(task, attempt)));
            pauses.Add(
                await _tasks.Admin.OneAsync<string>(
                    "select status || ' ' || round(extract(epoch from send_at - now()) / 10) * 10 from jobs.tasks where id = @task",
                    new { task }
                )
            );
        }

        Assert.Equal(["waiting 30", "waiting 120", "waiting 480", "waiting 1920"], pauses[..4]);
        Assert.StartsWith("failed", pauses[4], StringComparison.Ordinal);
        await _tasks.SkipWaitingAsync(task);
        Assert.DoesNotContain($"{task} 5", await TakeAsync(_worker));
        Assert.Empty(await StartAsync(task, 5));
        Assert.Equal("failed 5", await _tasks.StateAsync(task));
    }

    [Fact]
    public async Task ATaskOfALostWorkerComesBackAndTheLateResultIsRefused()
    {
        var task = await _tasks.OrderAsync();
        var lost = Assert.Single(await StartAsync(task, 0));
        Assert.DoesNotContain($"{task} 1", await TakeAsync(_worker));

        await _tasks.SkipWaitingAsync(task);
        Assert.Contains($"{task} 1", await TakeAsync(_worker));

        await _worker.AssertRefusedAsync("U0003", "call jobs_internal.task_finish(@lost)", new { lost });
        await FailAsync(lost);
        Assert.Equal(["interrupted"], await _tasks.RunsAsync(task));
        Assert.Single(await StartAsync(task, 1));
    }

    /// <summary>Otherwise a task that kills the worker would come back forever.</summary>
    [Fact]
    public async Task ALostWorkerCountsAsAnAttempt()
    {
        var task = await _tasks.OrderAsync();
        for (var attempt = 0; attempt < 5; attempt++)
        {
            Assert.Single(await StartAsync(task, attempt));
            await _tasks.SkipWaitingAsync(task);
            await TakeAsync(_worker);
        }

        Assert.Equal("failed 5", await _tasks.StateAsync(task));
    }

    [Fact]
    public async Task ALostMessageIsSentAgain()
    {
        var task = await _tasks.OrderAsync();
        await TakeAsync(_worker);
        await PublishedAsync(task);
        Assert.Equal("published 0", await _tasks.StateAsync(task));
        await _tasks.SkipWaitingAsync(task);

        Assert.Contains($"{task} 0", await TakeAsync(_worker));
        Assert.Equal("waiting 0", await _tasks.StateAsync(task));
    }

    [Fact]
    public async Task TheWorkerMayBeFasterThanTheConfirmation()
    {
        var task = await _tasks.OrderAsync();
        await TakeAsync(_worker);
        Assert.Single(await StartAsync(task, 0));

        await PublishedAsync(task);

        Assert.Equal("running 1", await _tasks.StateAsync(task));
    }

    private Task PublishedAsync(Guid task) =>
        _worker.ExecuteAsync("call jobs_internal.task_published(@task, 0)", new { task });

    private Task FailAsync(Guid run) =>
        _worker.ExecuteAsync("call jobs_internal.task_fail(@run, 'test', 'It did not work.')", new { run });

    private Task<List<Guid>> StartAsync(Guid task, int attempt) =>
        _worker.RowsAsync<Guid>("select run_id from jobs_internal.task_start(@task, @attempt)", new { task, attempt });

    private static Task<List<string>> TakeAsync(NpgsqlConnection connection) =>
        connection.RowsAsync<string>("select task_id || ' ' || attempt from jobs_internal.tasks_take(1000)");
}
