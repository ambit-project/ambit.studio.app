namespace Studio.Crm.Tests.Activities;

public sealed class ActivitiesTests(TestDatabase database) : IAsyncLifetime
{
    private static readonly DateTime Noon = new(2030, 5, 10, 10, 0, 0, DateTimeKind.Utc);

    private SalesPerson _anna = null!;

    public async ValueTask InitializeAsync() => _anna = await SalesPerson.StartAsync(database);

    public ValueTask DisposeAsync() => _anna.DisposeAsync();

    [Fact]
    public async Task WhatIsDoneCannotBeChanged()
    {
        var activity = await _anna.PlanAsync(Noon);
        await _anna.Crm.CallAsync(
            "crm_app.activity_complete",
            ("id", activity),
            ("row_version", await _anna.VersionAsync("activities", activity))
        );
        Assert.Equal(
            "false",
            await _anna.Crm.OneAsync($"select is_open::text from crm_app.activities where id = '{activity}'")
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
        await _anna.PlanAsync(Noon, ("ends_at", Noon));
    }

    [Fact]
    public async Task TheCompanyComesFromTheLead()
    {
        var company = await _anna.AddCompanyAsync("Of the lead");
        var lead = await _anna.AddLeadAsync(company);
        var activity = await _anna.PlanAsync(Noon, ("lead_id", lead), ("company_id", await _anna.AddCompanyAsync()));

        Assert.Equal(
            "Of the lead, A new page",
            await _anna.Crm.OneAsync(
                $"select company_name || ', ' || lead_title from crm_app.activities where id = '{activity}'"
            )
        );
    }

    [Fact]
    public async Task ALeadWaitsUntilTheNextStepIsPlanned()
    {
        var lead = await _anna.AddLeadAsync();
        var waiting = $"select id::text from crm_app.leads_without_next_step where id = '{lead}'";
        Assert.Single(await _anna.Crm.RowsAsync(waiting));

        var activity = await _anna.PlanAsync(Noon, ("lead_id", lead));
        Assert.Empty(await _anna.Crm.RowsAsync(waiting));

        await _anna.Crm.CallAsync(
            "crm_app.activity_complete",
            ("id", activity),
            ("row_version", await _anna.VersionAsync("activities", activity))
        );
        Assert.Single(await _anna.Crm.RowsAsync(waiting));
    }
}
