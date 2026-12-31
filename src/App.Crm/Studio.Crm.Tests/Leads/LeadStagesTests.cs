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
        person.Crm.RowsAsync<string>(
            "select concat_ws(' > ', from_stage, to_stage) from crm_app.lead_stage_history where lead_id = @lead order by id",
            new { lead }
        );

    private async Task MoveAsync(Guid lead, string stage, long version) =>
        await _anna.Crm.ChangeAsync(
            "crm_app.lead_change_stage",
            new
            {
                id = lead,
                stage,
                row_version = version,
            }
        );

    [Fact]
    public async Task AClosedLeadStaysAsItIs()
    {
        var lead = await _ewa.AddLeadAsync();
        await _ewa.WinAsync(lead);
        var version = await _ewa.VersionAsync("leads", lead);

        await RefusedAsync("lead_win");
        await RefusedAsync("lead_lose", new() { ["reason"] = "x" });
        await RefusedAsync("lead_change_stage", new() { ["stage"] = "new" });
        await RefusedAsync("lead_assign", new() { ["owner_id"] = _anna.Id });
        await RefusedAsync(
            "lead_update",
            new()
            {
                ["title"] = "x",
                ["estimated_value"] = 1m,
                ["currency_code"] = "PLN",
            }
        );
        Assert.Equal("won", await _ewa.StageAsync(lead));

        Task RefusedAsync(string procedure, Dictionary<string, object?>? more = null) =>
            _ewa.Crm.AssertCallRefusedAsync(
                "U1911",
                null,
                $"crm_app.{procedure}",
                new Dictionary<string, object?>(more ?? []) { ["id"] = lead, ["row_version"] = version }
            );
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
            new { id = lead, row_version = await _anna.VersionAsync("leads", lead) }
        );
        await MoveAsync(lead, "contacted", await _anna.VersionAsync("leads", lead));
        await _anna.WinAsync(lead);

        var reopened = await _anna.Crm.ChangeAsync(
            "crm_app.lead_reopen",
            new { id = lead, row_version = await _anna.VersionAsync("leads", lead) }
        );

        Assert.Equal(await _anna.VersionAsync("leads", lead), reopened);
        Assert.Equal(["new", "new > contacted", "contacted > won", "won > contacted"], await HistoryAsync(_anna, lead));
        Assert.Single(
            await _anna.Crm.RowsAsync<string>("select name from crm_app.clients where id = @company", new { company })
        );
    }

    [Fact]
    public async Task LosingNeedsAReason()
    {
        var lead = await _anna.AddLeadAsync();
        var version = await _anna.VersionAsync("leads", lead);

        await _anna.Crm.AssertCallRefusedAsync(
            "U1021",
            "reason",
            "crm_app.lead_lose",
            new
            {
                id = lead,
                row_version = version,
                reason = " ",
            }
        );
        await _anna.Crm.CallAsync(
            "crm_app.lead_lose",
            new
            {
                id = lead,
                row_version = version,
                reason = "Too expensive",
            }
        );

        Assert.Equal(
            "lost, Too expensive",
            await _anna.Crm.OneAsync<string>(
                "select stage || ', ' || lost_reason from crm_app.leads where id = @lead",
                new { lead }
            )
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
                new
                {
                    id = lead,
                    stage,
                    row_version = version,
                }
            );
        }

        await MoveAsync(lead, "new", version);
        await MoveAsync(lead, "offer", version);

        Assert.Equal(["new", "new > offer"], await HistoryAsync(_anna, lead));
        await _anna.Crm.AssertCallRefusedAsync(
            "U1901",
            null,
            "crm_app.lead_win",
            new { id = lead, row_version = version }
        );
    }
}
