namespace Studio.Crm.Tests.Leads;

public sealed class LeadStagesTests(TestDatabase database) : IAsyncLifetime
{
    private SalesPerson _anna = null!;
    private SalesPerson _piotr = null!;
    private SalesPerson _ewa = null!;

    public async ValueTask InitializeAsync()
    {
        _anna = await SalesPerson.StartAsync(database);
        _piotr = await SalesPerson.StartAsync(database);
        _ewa = await SalesPerson.StartAsync(database, "sales_manager");
    }

    public async ValueTask DisposeAsync()
    {
        await _anna.DisposeAsync();
        await _piotr.DisposeAsync();
        await _ewa.DisposeAsync();
    }

    private static Task<List<string>> HistoryAsync(SalesPerson person, Guid lead) =>
        person.Crm.RowsAsync(
            $"select concat_ws(' > ', from_stage, to_stage) from crm_app.lead_stage_history where lead_id = '{lead}' order by id"
        );

    private async Task MoveAsync(Guid lead, string stage, long version) =>
        await _anna.Crm.CallAsync(
            "crm_app.lead_change_stage",
            ("id", lead),
            ("stage", stage),
            ("row_version", version)
        );

    [Fact]
    public async Task AClosedLeadStaysAsItIs()
    {
        var lead = await _ewa.AddLeadAsync();
        await _ewa.WinAsync(lead);
        (string Name, object? Value)[] key = [("id", lead), ("row_version", await _ewa.VersionAsync("leads", lead))];

        await _ewa.Crm.AssertCallRefusedAsync("U1911", null, "crm_app.lead_win", key);
        await _ewa.Crm.AssertCallRefusedAsync("U1911", null, "crm_app.lead_lose", [.. key, ("reason", "x")]);
        await _ewa.Crm.AssertCallRefusedAsync("U1911", null, "crm_app.lead_change_stage", [.. key, ("stage", "new")]);
        await _ewa.Crm.AssertCallRefusedAsync("U1911", null, "crm_app.lead_assign", [.. key, ("owner_id", _anna.Id)]);
        await _ewa.Crm.AssertCallRefusedAsync(
            "U1911",
            null,
            "crm_app.lead_update",
            [.. key, ("title", "x"), ("estimated_value", 1m), ("currency_code", "PLN")]
        );
        Assert.Equal("won", await _ewa.StageAsync(lead));
    }

    [Fact]
    public async Task ReopeningReturnsToTheStageBeforeAndKeepsTheClient()
    {
        var company = await _anna.AddCompanyAsync();
        var lead = await _anna.AddLeadAsync(company);
        await _anna.Crm.AssertCallRefusedAsync(
            "U1914",
            null,
            "crm_app.lead_reopen",
            ("id", lead),
            ("row_version", await _anna.VersionAsync("leads", lead))
        );
        await MoveAsync(lead, "contacted", await _anna.VersionAsync("leads", lead));
        await _anna.WinAsync(lead);

        var reopened = await _anna.Crm.CallAsync(
            "crm_app.lead_reopen",
            ("id", lead),
            ("row_version", await _anna.VersionAsync("leads", lead))
        );

        Assert.Equal(await _anna.VersionAsync("leads", lead), reopened["p_row_version"]);
        Assert.Equal(["new", "new > contacted", "contacted > won", "won > contacted"], await HistoryAsync(_anna, lead));
        Assert.Single(await _anna.Crm.RowsAsync($"select name from crm_app.clients where id = '{company}'"));
    }

    [Fact]
    public async Task LosingNeedsAReason()
    {
        var lead = await _anna.AddLeadAsync();
        (string Name, object? Value)[] key = [("id", lead), ("row_version", await _anna.VersionAsync("leads", lead))];

        await _anna.Crm.AssertCallRefusedAsync("U1021", "reason", "crm_app.lead_lose", [.. key, ("reason", " ")]);
        await _anna.Crm.CallAsync("crm_app.lead_lose", [.. key, ("reason", "Too expensive")]);

        Assert.Equal(
            "lost, Too expensive",
            await _anna.Crm.OneAsync($"select stage || ', ' || lost_reason from crm_app.leads where id = '{lead}'")
        );
    }

    [Fact]
    public async Task AStageChangesOnlyBetweenOpenOnes()
    {
        var lead = await _anna.AddLeadAsync();
        var version = await _anna.VersionAsync("leads", lead);
        foreach (var stage in (string?[])["won", "lost", "other", null])
        {
            await _anna.Crm.AssertCallRefusedAsync(
                "U1027",
                "stage",
                "crm_app.lead_change_stage",
                ("id", lead),
                ("stage", stage),
                ("row_version", version)
            );
        }

        await MoveAsync(lead, "new", version);
        await MoveAsync(lead, "offer", version);

        Assert.Equal(["new", "new > offer"], await HistoryAsync(_anna, lead));
        await _anna.Crm.AssertCallRefusedAsync(
            "U1901",
            null,
            "crm_app.lead_win",
            ("id", lead),
            ("row_version", version)
        );
    }
}
