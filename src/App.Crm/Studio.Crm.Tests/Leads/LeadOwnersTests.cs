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
        await _anna.Crm.CreateAsync(
            "crm_app.activity_create",
            new
            {
                kind = "call",
                title = "Call",
                starts_at = DateTime.UtcNow,
                lead_id = lead,
            }
        );
        var version = await _anna.VersionAsync("leads", lead);
        string[] queries =
        [
            "select count(*) from crm_app.leads where id = @lead",
            "select count(*) from crm_app.leads_without_next_step where id = @lead",
            "select count(*) from crm_app.lead_stage_history where lead_id = @lead",
            "select count(*) from crm_app.lead_changes where lead_id = @lead",
            "select count(*) from crm_app.activities where lead_id = @lead",
            "select count(*) from crm_app.calendar(current_date - 1, current_date + 1) where lead_id = @lead",
            "select total from crm_app.leads_count(p_owner_id => @anna)",
        ];

        foreach (var query in queries)
        {
            Assert.Equal(0, await _piotr.Crm.OneAsync<long>(query, new { lead, anna = _anna.Id }));
        }
        await RefusedAsync("lead_win");
        await RefusedAsync("lead_reopen");
        await RefusedAsync("lead_lose", new() { ["reason"] = "x" });
        await RefusedAsync("lead_change_stage", new() { ["stage"] = "offer" });
        await RefusedAsync(
            "lead_update",
            new()
            {
                ["title"] = "x",
                ["estimated_value"] = 1m,
                ["currency_code"] = "PLN",
            }
        );
        await _piotr.Crm.AssertCallRefusedAsync(
            "U1034",
            "lead_id",
            "crm_app.activity_create",
            new
            {
                kind = "call",
                title = "Call",
                starts_at = DateTime.UtcNow,
                lead_id = lead,
            },
            "id"
        );
        Assert.Equal(version, await _anna.VersionAsync("leads", lead));
        Assert.Equal(version, await _ewa.VersionAsync("leads", lead));

        Task RefusedAsync(string procedure, Dictionary<string, object?>? more = null) =>
            _piotr.Crm.AssertCallRefusedAsync(
                "U1402",
                null,
                $"crm_app.{procedure}",
                new Dictionary<string, object?>(more ?? []) { ["id"] = lead, ["row_version"] = version }
            );
    }

    [Fact]
    public async Task OnlyAManagerGivesALeadToSomebodyElse()
    {
        var lead = await _anna.AddLeadAsync();
        await _anna.Crm.CreateAsync(
            "crm_app.activity_create",
            new
            {
                kind = "follow_up",
                title = "Ask again",
                starts_at = DateTime.UtcNow.AddDays(1),
                lead_id = lead,
            }
        );
        var delivery = await database.AddPersonAsync(["delivery"]);
        var version = await _anna.VersionAsync("leads", lead);

        await _anna.Crm.AssertCallRefusedAsync("U1301", null, "crm_app.lead_assign", To(_piotr.Id));
        await _anna.Crm.AssertCallRefusedAsync(
            "U1301",
            "owner_id",
            "crm_app.lead_create",
            new
            {
                company_id = await _anna.AddCompanyAsync(),
                title = "X",
                estimated_value = 1m,
                owner_id = _piotr.Id,
            },
            "id"
        );
        await _ewa.Crm.AssertCallRefusedAsync("U1023", "owner_id", "crm_app.lead_assign", To(delivery.Id));
        await _ewa.Crm.CallAsync("crm_app.lead_assign", To(_piotr.Id));

        Assert.Empty(
            await _anna.Crm.RowsAsync<string>("select title from crm_app.leads where id = @lead", new { lead })
        );
        Assert.Equal(
            _piotr.Id,
            await _piotr.Crm.OneAsync<Guid>(
                "select assignee_id from crm_app.activities where lead_id = @lead",
                new { lead }
            )
        );

        object To(Guid person) =>
            new
            {
                id = lead,
                row_version = version,
                owner_id = person,
            };
    }
}
