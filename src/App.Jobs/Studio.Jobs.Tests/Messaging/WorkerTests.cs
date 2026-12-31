using System.Net;
using Microsoft.Extensions.Options;
using Studio.Jobs.Worker.Messaging;
using Studio.Jobs.Worker.Tasks;

namespace Studio.Jobs.Tests.Messaging;

/// <summary>The whole way, through a real RabbitMQ, with something breaking at each step.</summary>
[Collection("jobs")]
public sealed class WorkerTests(TestDatabase database, TestBroker broker) : IAsyncLifetime
{
    private const string Secret = "anna@client.example";

    private Support.Tasks _tasks = null!;

    public async ValueTask InitializeAsync() => _tasks = await Support.Tasks.StartAsync(database);

    public ValueTask DisposeAsync() => _tasks.DisposeAsync();

    [Fact]
    public async Task ATaskIsDoneOnceOnBehalfOfWhoOrderedIt()
    {
        await using var worker = new TestWorker(database, broker, Doing((_, _) => Task.CompletedTask));
        var task = await _tasks.OrderAsync();

        await _tasks.UntilAsync(task, "done 1");

        Assert.Equal(1, await _tasks.ResultsAsync(task));
        Assert.Equal(["done"], await _tasks.RunsAsync(task));
        Assert.Equal((HttpStatusCode.OK, "Healthy"), await worker.HealthAsync());
    }

    /// <summary>As after a failure between sending a message and marking the task.</summary>
    [Fact]
    public async Task TheSameMessageTwiceDoesTheTaskOnce()
    {
        var done = 0;
        await using var worker = new TestWorker(
            database,
            broker,
            Doing(
                (_, _) =>
                {
                    Interlocked.Increment(ref done);
                    return Task.CompletedTask;
                }
            )
        );
        await using var transaction = await _tasks.Admin.BeginTransactionAsync(TestContext.Current.CancellationToken);
        var task = await _tasks.OrderAsync();
        // Not for the relay.
        await _tasks.Admin.ExecuteAsync(
            "update jobs.tasks set send_at = now() + interval '1 hour' where id = @task",
            new { task }
        );
        await transaction.CommitAsync(TestContext.Current.CancellationToken);

        await worker.SendAsync(new RunTask(task, 0));
        await worker.SendAsync(new RunTask(task, 0));

        await Support.Tasks.UntilAsync(() =>
            Task.FromResult(worker.Log.Contains($"Task {task} is already done", StringComparison.Ordinal))
        );
        await _tasks.UntilAsync(task, "done 1");
        Assert.Equal(1, done);
        Assert.Equal(1, await _tasks.ResultsAsync(task));
    }

    [Fact]
    public async Task WithoutRabbitMqTasksWaitAndNoAttemptIsLost()
    {
        await using var worker = new TestWorker(database, broker, Doing((_, _) => Task.CompletedTask));
        Guid task;
        await broker.StopAsync();
        try
        {
            task = await _tasks.OrderAsync();
            await Support.Tasks.UntilAsync(() =>
                Task.FromResult(worker.Log.Contains("Tasks were not given to RabbitMQ", StringComparison.Ordinal))
            );
            Assert.Equal("waiting 0", await _tasks.StateAsync(task));

            await _tasks.Admin.ExecuteAsync(
                "update jobs.tasks set due_at = now() - interval '2 minutes' where id = @task",
                new { task }
            );
            // Something to look at, but no reason to restart it.
            Assert.Equal((HttpStatusCode.OK, "Degraded"), await worker.HealthAsync());
        }
        finally
        {
            await broker.StartAsync();
        }

        await _tasks.UntilAsync(task, "done 1");
        Assert.Equal(1, await _tasks.ResultsAsync(task));
        Assert.Equal((HttpStatusCode.OK, "Healthy"), await worker.HealthAsync());
    }

    [Fact]
    public async Task WhatFailedOnceIsDoneTheSecondTime()
    {
        var attempts = 0;
        await using var worker = new TestWorker(
            database,
            broker,
            Doing(
                (_, _) =>
                    Interlocked.Increment(ref attempts) == 1
                        ? throw new TaskFailedException("printer_busy", "The printer is busy.")
                        : Task.CompletedTask
            )
        );
        var task = await _tasks.OrderAsync();
        await _tasks.UntilAsync(task, "waiting 1");
        Assert.Equal(0, await _tasks.ResultsAsync(task));

        await _tasks.SkipWaitingAsync(task);
        await _tasks.UntilAsync(task, "done 2");

        Assert.Equal(["printer_busy", "done"], await _tasks.RunsAsync(task));
        Assert.Equal(1, await _tasks.ResultsAsync(task));
    }

    [Fact]
    public async Task WhatAlwaysFailsStaysAsFailedAndSaysNothingOfTheData()
    {
        await using var worker = new TestWorker(
            database,
            broker,
            Doing((_, _) => throw new InvalidOperationException($"Refused {Secret}"))
        );
        var task = await _tasks.OrderAsync();
        for (var attempt = 1; attempt < 5; attempt++)
        {
            await _tasks.UntilAsync(task, $"waiting {attempt}");
            await _tasks.SkipWaitingAsync(task);
        }

        await _tasks.UntilAsync(task, "failed 5");

        Assert.Equal(
            "unexpected: An error in the program: InvalidOperationException.",
            await _tasks.Admin.OneAsync<string>(
                "select error_code || ': ' || error from jobs.task_runs where task_id = @task and attempt = 5",
                new { task }
            )
        );
        Assert.Contains("failed with unexpected", worker.Log, StringComparison.Ordinal);
        Assert.DoesNotContain(Secret, worker.Log, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ATaskInterruptedInTheMiddleIsDoneByTheNextWorker()
    {
        var started = new TaskCompletionSource();
        Guid task;
        await using (
            new TestWorker(
                database,
                broker,
                Doing(
                    async (_, token) =>
                    {
                        started.SetResult();
                        await Task.Delay(Timeout.Infinite, token);
                    }
                )
            )
        )
        {
            task = await _tasks.OrderAsync();
            await started.Task.WaitAsync(TimeSpan.FromSeconds(20), TestContext.Current.CancellationToken);
        }
        Assert.Equal("running 1", await _tasks.StateAsync(task));

        await using var second = new TestWorker(database, broker, Doing((_, _) => Task.CompletedTask));
        await _tasks.SkipWaitingAsync(task);
        await _tasks.UntilAsync(task, "done 2");

        Assert.Equal(["interrupted", "done"], await _tasks.RunsAsync(task));
        Assert.Equal(1, await _tasks.ResultsAsync(task));
    }

    [Fact]
    public async Task AnUnknownKindDoesNotStopTheOthers()
    {
        await using var worker = new TestWorker(database, broker, Doing((_, _) => Task.CompletedTask));
        var unknown = await _tasks.OrderAsync(Support.Tasks.Unknown);
        var known = await _tasks.OrderAsync();

        await _tasks.UntilAsync(known, "done 1");
        await _tasks.UntilAsync(unknown, "waiting 1");

        Assert.Equal(["unknown_kind"], await _tasks.RunsAsync(unknown));
    }

    [Fact]
    public async Task SlowMailHoldsUpNoDocuments()
    {
        var mayGo = new TaskCompletionSource();
        await using var worker = new TestWorker(
            database,
            broker,
            Doing((_, _) => Task.CompletedTask),
            new TestHandler(Support.Tasks.Mail, (_, token) => mayGo.Task.WaitAsync(token))
        );
        var mail = await _tasks.OrderAsync(Support.Tasks.Mail);
        await _tasks.UntilAsync(mail, "running 1");
        var document = await _tasks.OrderAsync();

        await _tasks.UntilAsync(document, "done 1");
        Assert.Equal("running 1", await _tasks.StateAsync(mail));
        mayGo.SetResult();
        await _tasks.UntilAsync(mail, "done 1");
    }

    [Theory]
    [InlineData("DB_PASSWORD")]
    [InlineData("RABBITMQ_PASSWORD")]
    public async Task DoesNotStartWithoutAPassword(string name)
    {
        await using var service = Service.Start<Program>(database, settings: [.. broker.Settings, (name, "")]);

        Assert.Throws<OptionsValidationException>(service.CreateClient);
    }

    [Fact]
    public async Task AliveButNotReadyWhenTheDatabaseRefuses()
    {
        await using var service = Service.Start<Program>(database, password: "wrong", settings: broker.Settings);
        using var client = service.CreateClient();
        var token = TestContext.Current.CancellationToken;

        Assert.Equal("Healthy", await client.GetStringAsync("/health/live", token));
        using var ready = await client.GetAsync("/health/ready", token);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, ready.StatusCode);
    }

    private static TestHandler Doing(Func<StartedTask, CancellationToken, Task> work) =>
        new(Support.Tasks.Documents, work);
}
