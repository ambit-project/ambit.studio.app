namespace Studio.Crm.Tests.Activities;

public sealed class ActivitiesTests(TestDatabase database) : IAsyncLifetime
{
    private static readonly DateTime Noon = new(2030, 5, 10, 10, 0, 0, DateTimeKind.Utc);

    private SalesPerson _anna = null!;

    public async ValueTask InitializeAsync() => _anna = await SalesPerson.StartAsync(database);

    public ValueTask DisposeAsync() => _anna.DisposeAsync();

    private static async Task<Guid> PlanAsync(
        SalesPerson person,
        DateTime start,
        params (string Name, object? Value)[] more
    ) =>
        (Guid)
            (
                await person.Crm.CallAsync(
                    "crm_app.activity_create",
                    [("kind", "meeting"), ("title", "Meeting"), ("starts_at", start), ("id", null), .. more]
                )
            )["p_id"]!;

    [Fact]
    public async Task WhatIsDoneCannotBeChanged()
    {
        var activity = await PlanAsync(_anna, Noon);
        await _anna.Crm.CallAsync(
            "crm_app.activity_complete",
            ("id", activity),
            ("row_version", await _anna.VersionAsync("activities", activity))
        );
        (string Name, object? Value)[] key =
        [
            ("id", activity),
            ("row_version", await _anna.VersionAsync("activities", activity)),
        ];

        await _anna.Crm.AssertCallRefusedAsync("U1913", null, "crm_app.activity_complete", key);
        await _anna.Crm.AssertCallRefusedAsync("U1913", null, "crm_app.activity_delete", key);
        await _anna.Crm.AssertCallRefusedAsync(
            "U1913",
            null,
            "crm_app.activity_update",
            [.. key, ("kind", "call"), ("title", "X"), ("starts_at", Noon)]
        );
    }

    [Fact]
    public async Task TheEndIsNotBeforeTheStart()
    {
        await _anna.Crm.AssertCallRefusedAsync(
            "U1031",
            "ends_at",
            "crm_app.activity_create",
            ("kind", "call"),
            ("title", "X"),
            ("starts_at", Noon),
            ("id", null),
            ("ends_at", Noon.AddMinutes(-1))
        );
        await PlanAsync(_anna, Noon, ("ends_at", Noon));
    }

    [Fact]
    public async Task TheCompanyComesFromTheLead()
    {
        var company = await _anna.AddCompanyAsync("Of the lead");
        var lead = await _anna.AddLeadAsync(company);
        var activity = await PlanAsync(_anna, Noon, ("lead_id", lead), ("company_id", await _anna.AddCompanyAsync()));

        Assert.Equal(
            "Of the lead, A new page",
            await _anna.Crm.OneAsync(
                $"select company_name || ', ' || lead_title from crm_app.activities where id = '{activity}'"
            )
        );
    }

    [Fact]
    public async Task ACalendarIsPrivateUnlessItIsAboutMyLead()
    {
        await using var ewa = await SalesPerson.StartAsync(database, "sales_manager");
        var own = await PlanAsync(ewa, Noon);
        var aboutLead = await PlanAsync(ewa, Noon, ("lead_id", await _anna.AddLeadAsync()));

        Assert.Equal(
            [$"{aboutLead}"],
            await _anna.Crm.RowsAsync($"select id::text from crm_app.activities where id in ('{own}', '{aboutLead}')")
        );
        await _anna.Crm.AssertCallRefusedAsync(
            "U1301",
            "assignee_id",
            "crm_app.activity_create",
            ("kind", "call"),
            ("title", "X"),
            ("starts_at", Noon),
            ("id", null),
            ("assignee_id", ewa.Id)
        );
    }

    /// <summary>In Poland 10 May starts at 22:00 UTC of the day before.</summary>
    [Fact]
    public async Task TheCalendarCountsDaysInPoland()
    {
        var midnight = Noon.Date.AddHours(-2);
        await PlanAsync(_anna, midnight.AddMinutes(-1));
        var first = await PlanAsync(_anna, midnight);
        var overnight = await PlanAsync(_anna, midnight.AddHours(-3), ("ends_at", midnight.AddHours(1)));
        var last = await PlanAsync(_anna, midnight.AddDays(1).AddMinutes(-1));
        await PlanAsync(_anna, midnight.AddDays(1));

        Assert.Equal(
            [$"{overnight}", $"{first}", $"{last}"],
            await _anna.Crm.RowsAsync(
                $"select id::text from crm_app.calendar('2030-05-10', '2030-05-10', '{_anna.Id}')"
            )
        );
    }

    [Fact]
    public async Task ALeadWaitsUntilTheNextStepIsPlanned()
    {
        var lead = await _anna.AddLeadAsync();
        var waiting = $"select id::text from crm_app.leads_without_next_step where id = '{lead}'";
        Assert.Single(await _anna.Crm.RowsAsync(waiting));

        var activity = await PlanAsync(_anna, Noon, ("lead_id", lead));
        Assert.Empty(await _anna.Crm.RowsAsync(waiting));

        await _anna.Crm.CallAsync(
            "crm_app.activity_complete",
            ("id", activity),
            ("row_version", await _anna.VersionAsync("activities", activity))
        );
        Assert.Single(await _anna.Crm.RowsAsync(waiting));
    }

    [Fact]
    public async Task TheDashboardIsAboutThePersonWhoAsks()
    {
        await using var ewa = await SalesPerson.StartAsync(database, "sales_manager");
        await _anna.AddLeadAsync();
        await PlanAsync(_anna, DateTime.UtcNow.AddDays(-2));
        await PlanAsync(_anna, DateTime.UtcNow, ("lead_id", await _anna.AddLeadAsync()));
        await PlanAsync(_anna, DateTime.UtcNow.AddDays(2));
        const string sql = """
            select concat_ws(' ', overdue_count, today_count, open_leads_count, leads_without_next_step_count)
            from crm_app.dashboard()
            """;

        Assert.Equal("1 1 2 1", await _anna.Crm.OneAsync(sql));
        Assert.Equal("0 0 0 0", await ewa.Crm.OneAsync(sql));
    }
}
