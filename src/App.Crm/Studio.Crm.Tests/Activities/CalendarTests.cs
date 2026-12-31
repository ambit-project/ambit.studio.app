namespace Studio.Crm.Tests.Activities;

public sealed class CalendarTests(TestDatabase database) : IAsyncLifetime
{
    private static readonly DateTime Noon = new(2030, 5, 10, 10, 0, 0, DateTimeKind.Utc);

    private SalesPerson _anna = null!;

    public async ValueTask InitializeAsync() => _anna = await SalesPerson.StartAsync(database);

    public ValueTask DisposeAsync() => _anna.DisposeAsync();

    [Fact]
    public async Task ACalendarIsPrivateUnlessItIsAboutMyLead()
    {
        await using var ewa = await SalesPerson.StartAsync(database, "sales_manager");
        var own = await ewa.PlanAsync(Noon);
        var aboutLead = await ewa.PlanAsync(Noon, new() { ["lead_id"] = await _anna.AddLeadAsync() });

        Assert.Equal(
            [aboutLead],
            await _anna.Crm.RowsAsync<Guid>(
                "select id from crm_app.activities where id in (@own, @aboutLead)",
                new { own, aboutLead }
            )
        );
        await _anna.Crm.AssertCallRefusedAsync(
            "U1301",
            "assignee_id",
            "crm_app.activity_create",
            new
            {
                kind = "call",
                title = "X",
                starts_at = Noon,
                assignee_id = ewa.Id,
            },
            "id"
        );
    }

    /// <summary>In Poland 10 May starts at 22:00 UTC of the day before.</summary>
    [Fact]
    public async Task TheCalendarCountsDaysInPoland()
    {
        var midnight = Noon.Date.AddHours(-2);
        await _anna.PlanAsync(midnight.AddMinutes(-1));
        var first = await _anna.PlanAsync(midnight);
        var overnight = await _anna.PlanAsync(midnight.AddHours(-3), new() { ["ends_at"] = midnight.AddHours(1) });
        var last = await _anna.PlanAsync(midnight.AddDays(1).AddMinutes(-1));
        await _anna.PlanAsync(midnight.AddDays(1));

        Assert.Equal(
            [overnight, first, last],
            await _anna.Crm.RowsAsync<Guid>(
                "select id from crm_app.calendar('2030-05-10', '2030-05-10', @anna)",
                new { anna = _anna.Id }
            )
        );
    }
}
