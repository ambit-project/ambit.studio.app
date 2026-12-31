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
        await _anna.Crm.ChangeAsync(
            "crm_app.activity_complete",
            new { id = activity, row_version = await _anna.VersionAsync("activities", activity) }
        );
        Assert.False(
            await _anna.Crm.OneAsync<bool>(
                "select is_open from crm_app.activities where id = @activity",
                new { activity }
            )
        );
        var version = await _anna.VersionAsync("activities", activity);

        await RefusedAsync("activity_complete");
        await RefusedAsync("activity_delete");
        await RefusedAsync(
            "activity_update",
            new()
            {
                ["kind"] = "call",
                ["title"] = "X",
                ["starts_at"] = Noon,
            }
        );

        Task RefusedAsync(string procedure, Dictionary<string, object?>? more = null) =>
            _anna.Crm.AssertCallRefusedAsync(
                "U1913",
                null,
                $"crm_app.{procedure}",
                new Dictionary<string, object?>(more ?? []) { ["id"] = activity, ["row_version"] = version }
            );
    }

    [Fact]
    public async Task TheEndIsNotBeforeTheStart()
    {
        await _anna.Crm.AssertCallRefusedAsync(
            "U1031",
            "ends_at",
            "crm_app.activity_create",
            new
            {
                kind = "call",
                title = "X",
                starts_at = Noon,
                ends_at = Noon.AddMinutes(-1),
            },
            "id"
        );
        await _anna.PlanAsync(Noon, new() { ["ends_at"] = Noon });
    }

    [Fact]
    public async Task TheCompanyComesFromTheLead()
    {
        var company = await _anna.AddCompanyAsync("Of the lead");
        var lead = await _anna.AddLeadAsync(company);
        var activity = await _anna.PlanAsync(
            Noon,
            new() { ["lead_id"] = lead, ["company_id"] = await _anna.AddCompanyAsync() }
        );

        Assert.Equal(
            "Of the lead, A new page",
            await _anna.Crm.OneAsync<string>(
                "select company_name || ', ' || lead_title from crm_app.activities where id = @activity",
                new { activity }
            )
        );
    }

    [Fact]
    public async Task ALeadWaitsUntilTheNextStepIsPlanned()
    {
        var lead = await _anna.AddLeadAsync();

        Assert.Single(await WaitingAsync());

        var activity = await _anna.PlanAsync(Noon, new() { ["lead_id"] = lead });
        Assert.Empty(await WaitingAsync());

        await _anna.Crm.ChangeAsync(
            "crm_app.activity_complete",
            new { id = activity, row_version = await _anna.VersionAsync("activities", activity) }
        );
        Assert.Single(await WaitingAsync());

        Task<List<Guid>> WaitingAsync() =>
            _anna.Crm.RowsAsync<Guid>("select id from crm_app.leads_without_next_step where id = @lead", new { lead });
    }
}
