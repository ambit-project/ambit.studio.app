using Npgsql;

namespace Studio.Crm.Tests.Actions;

/// <summary>What is done becomes an action by itself, so nobody writes the same down twice.</summary>
public sealed class CompletedActivitiesTests(TestDatabase database) : IAsyncLifetime
{
    private static readonly DateTime LongAgo = new(2026, 5, 10, 10, 0, 0, DateTimeKind.Utc);

    private SalesPerson _anna = null!;

    public async ValueTask InitializeAsync() => _anna = await SalesPerson.StartAsync(database);

    public ValueTask DisposeAsync() => _anna.DisposeAsync();

    [Theory]
    [InlineData("call", null, "call now")]
    [InlineData("call", "call", "call now")]
    [InlineData("meeting", null, "meeting 2026-05-10")]
    [InlineData("follow_up", null, null)]
    [InlineData("follow_up", "email", "email now")]
    [InlineData("follow_up", "meeting", "meeting now")]
    [InlineData("task", null, null)]
    public async Task WhatIsLoggedDependsOnTheKind(string kind, string? action, string? logged)
    {
        var activity = await PlanAsync(kind);

        await _anna.CompleteAsync(activity, new() { ["action"] = action });

        Assert.Equal(logged is null ? [] : [logged], await LoggedAsync(activity));
    }

    [Theory]
    [InlineData("call", "email", null)]
    [InlineData("task", "call", null)]
    [InlineData("task", null, "Nobody would see it")]
    [InlineData("follow_up", "letter", null)]
    public async Task WhatWouldNotBeCountedIsRefused(string kind, string? action, string? comment)
    {
        var activity = await PlanAsync(kind);
        var version = await _anna.VersionAsync("activities", activity);

        var error = await Assert.ThrowsAsync<PostgresException>(() =>
            _anna.CompleteAsync(activity, new() { ["action"] = action, ["comment"] = comment })
        );

        Assert.Equal(kind == "follow_up" ? "U1035" : "U1037", error.SqlState);
        Assert.Equal(version, await _anna.VersionAsync("activities", activity));
    }

    [Fact]
    public async Task AMeetingInsideTheCompanyIsNotSelling()
    {
        var activity = await _anna.PlanAsync(LongAgo);

        await _anna.CompleteAsync(activity);

        Assert.Empty(await LoggedAsync(activity));
    }

    [Fact]
    public async Task AMeetingMarkedBeforeItsTimeHasJustEnded()
    {
        var activity = await _anna.PlanAsync(
            DateTime.UtcNow.AddHours(1),
            new() { ["company_id"] = await _anna.AddCompanyAsync() }
        );

        await _anna.CompleteAsync(activity);

        Assert.Equal(["meeting now"], await LoggedAsync(activity));
    }

    [Fact]
    public async Task TheActionBelongsToWhoHadItToDo()
    {
        await using var admin = await database.OpenAsync("postgres");
        await using var ewa = await SalesPerson.StartAsync(database, "sales_manager");
        var company = await _anna.AddCompanyAsync();
        var activity = await _anna.PlanAsync(LongAgo, new() { ["company_id"] = company });

        await ewa.CompleteAsync(activity, new() { ["comment"] = "They agreed" });

        Assert.Equal(
            $"{_anna.Id} They agreed",
            await ewa.Crm.OneAsync<string>(
                "select user_id || ' ' || comment from crm_app.sales_actions where activity_id = @activity",
                new { activity }
            )
        );
        Assert.Equal(company, await _anna.Crm.OneAsync<Guid>("select id from crm_app.companies_recent(1)"));
        Assert.Empty(
            await admin.RowsAsync<Guid>(
                "select company_id from crm.recent_companies where user_id = @ewa",
                new { ewa = ewa.Id }
            )
        );
    }

    [Fact]
    public async Task TwoAtTheSameTimeLogOneAction()
    {
        var activity = await PlanAsync("call");
        var version = await _anna.VersionAsync("activities", activity);
        await using var second = await database.OpenAsync("app");
        await second.ActAsAsync(_anna.Id);

        var results = await Task.WhenAll(TryAsync(_anna.Crm), TryAsync(second));

        Assert.Equal(["U1901", "done"], results.Order(StringComparer.Ordinal));
        Assert.Single(await LoggedAsync(activity));

        async Task<string> TryAsync(NpgsqlConnection connection)
        {
            try
            {
                await connection.ChangeAsync("crm_app.activity_complete", new { id = activity, row_version = version });
                return "done";
            }
            catch (PostgresException error)
            {
                return error.SqlState;
            }
        }
    }

    private async Task<Guid> PlanAsync(string kind) =>
        await _anna.PlanAsync(LongAgo, new() { ["company_id"] = await _anna.AddCompanyAsync() }, kind);

    private Task<List<string>> LoggedAsync(Guid activity) =>
        _anna.Crm.RowsAsync<string>(
            """
            select kind || ' ' || case when happened_at = created_at then 'now' else to_char(happened_at, 'YYYY-MM-DD') end
            from crm_app.sales_actions where activity_id = @activity
            """,
            new { activity }
        );
}
