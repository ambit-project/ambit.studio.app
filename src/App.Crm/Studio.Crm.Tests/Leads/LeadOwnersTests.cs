namespace Studio.Crm.Tests.Leads;

/// <summary>Who sees a lead, and who gives it to whom.</summary>
public sealed class LeadOwnersTests(TestDatabase database) : IAsyncLifetime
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

    [Fact]
    public async Task ALeadOfAnotherPersonDoesNotExist()
    {
        var lead = await _anna.AddLeadAsync();
        await _anna.Crm.CallAsync(
            "crm_app.activity_create",
            ("kind", "call"),
            ("title", "Call"),
            ("starts_at", DateTime.UtcNow),
            ("id", null),
            ("lead_id", lead)
        );
        var version = await _anna.VersionAsync("leads", lead);
        string[] queries =
        [
            $"select id::text from crm_app.leads where id = '{lead}'",
            $"select id::text from crm_app.leads_without_next_step where id = '{lead}'",
            $"select id::text from crm_app.lead_stage_history where lead_id = '{lead}'",
            $"select id::text from crm_app.lead_changes where lead_id = '{lead}'",
            $"select id::text from crm_app.activities where lead_id = '{lead}'",
            $"select id::text from crm_app.calendar(current_date - 1, current_date + 1) where lead_id = '{lead}'",
            $"select 'x' from crm_app.leads_count(p_owner_id => '{_anna.Id}') where total > 0",
        ];
        (string Name, object? Value)[] key = [("id", lead), ("row_version", version)];

        foreach (var query in queries)
        {
            Assert.Empty(await _piotr.Crm.RowsAsync(query));
        }
        await _piotr.Crm.AssertCallRefusedAsync("U1402", null, "crm_app.lead_win", key);
        await _piotr.Crm.AssertCallRefusedAsync("U1402", null, "crm_app.lead_reopen", key);
        await _piotr.Crm.AssertCallRefusedAsync("U1402", null, "crm_app.lead_lose", [.. key, ("reason", "x")]);
        await _piotr.Crm.AssertCallRefusedAsync(
            "U1402",
            null,
            "crm_app.lead_change_stage",
            [.. key, ("stage", "offer")]
        );
        await _piotr.Crm.AssertCallRefusedAsync(
            "U1402",
            null,
            "crm_app.lead_update",
            [.. key, ("title", "x"), ("estimated_value", 1m), ("currency_code", "PLN")]
        );
        await _piotr.Crm.AssertCallRefusedAsync(
            "U1034",
            "lead_id",
            "crm_app.activity_create",
            ("kind", "call"),
            ("title", "Call"),
            ("starts_at", DateTime.UtcNow),
            ("id", null),
            ("lead_id", lead)
        );
        Assert.Equal(version, await _anna.VersionAsync("leads", lead));
        Assert.Equal(version, await _ewa.VersionAsync("leads", lead));
    }

    [Fact]
    public async Task OnlyAManagerGivesALeadToSomebodyElse()
    {
        var lead = await _anna.AddLeadAsync();
        await _anna.Crm.CallAsync(
            "crm_app.activity_create",
            ("kind", "follow_up"),
            ("title", "Ask again"),
            ("starts_at", DateTime.UtcNow.AddDays(1)),
            ("id", null),
            ("lead_id", lead)
        );
        var delivery = await database.AddPersonAsync(["delivery"]);
        (string Name, object? Value)[] key = [("id", lead), ("row_version", await _anna.VersionAsync("leads", lead))];

        await _anna.Crm.AssertCallRefusedAsync("U1301", null, "crm_app.lead_assign", [.. key, ("owner_id", _piotr.Id)]);
        await _anna.Crm.AssertCallRefusedAsync(
            "U1301",
            "owner_id",
            "crm_app.lead_create",
            ("company_id", await _anna.AddCompanyAsync()),
            ("title", "X"),
            ("estimated_value", 1m),
            ("id", null),
            ("owner_id", _piotr.Id)
        );
        await _ewa.Crm.AssertCallRefusedAsync(
            "U1023",
            "owner_id",
            "crm_app.lead_assign",
            [.. key, ("owner_id", delivery.Id)]
        );
        await _ewa.Crm.CallAsync("crm_app.lead_assign", [.. key, ("owner_id", _piotr.Id)]);

        Assert.Empty(await _anna.Crm.RowsAsync($"select title from crm_app.leads where id = '{lead}'"));
        Assert.Equal(
            $"{_piotr.Id}",
            await _piotr.Crm.OneAsync($"select assignee_id::text from crm_app.activities where lead_id = '{lead}'")
        );
    }
}
