namespace Studio.Crm.Tests.Reports;

public sealed class DashboardTests(TestDatabase database) : IAsyncLifetime
{
    private SalesPerson _anna = null!;

    public async ValueTask InitializeAsync() => _anna = await SalesPerson.StartAsync(database);

    public ValueTask DisposeAsync() => _anna.DisposeAsync();

    [Fact]
    public async Task TheDashboardIsAboutThePersonWhoAsks()
    {
        await using var ewa = await SalesPerson.StartAsync(database, "sales_manager");
        await _anna.AddLeadAsync();
        await _anna.PlanAsync(DateTime.UtcNow.AddDays(-2));
        await _anna.PlanAsync(DateTime.UtcNow, ("lead_id", await _anna.AddLeadAsync()));
        await _anna.PlanAsync(DateTime.UtcNow.AddDays(2));
        const string sql = """
            select concat_ws(' ', overdue_count, today_count, open_leads_count, leads_without_next_step_count)
            from crm_app.dashboard()
            """;

        Assert.Equal("1 1 2 1", await _anna.Crm.OneAsync(sql));
        Assert.Equal("0 0 0 0", await ewa.Crm.OneAsync(sql));
    }
}
