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
        await _anna.PlanAsync(DateTime.UtcNow.AddMinutes(-1));
        var tomorrow = await _anna.Crm.OneAsync<DateTime>(
            """
            select (date_trunc('day', now() at time zone 'Europe/Warsaw') + interval '1 day') at time zone 'Europe/Warsaw'
            """
        );
        await _anna.PlanAsync(tomorrow.AddSeconds(-1), new() { ["lead_id"] = await _anna.AddLeadAsync() });
        await _anna.PlanAsync(tomorrow);
        await _anna.PlanAsync(DateTime.UtcNow.AddDays(2));
        const string sql = """
            select concat_ws(' ', overdue_count, today_count, open_leads_count, leads_without_next_step_count)
            from crm_app.dashboard()
            """;

        Assert.Equal("2 1 2 1", await _anna.Crm.OneAsync<string>(sql));
        // A manager has no tasks yet, but watches over the leads of everybody.
        Assert.True(
            await ewa.Crm.OneAsync<bool>(
                """
                select overdue_count + today_count = 0 and open_leads_count >= 2 and leads_without_next_step_count >= 1
                from crm_app.dashboard()
                """
            )
        );
    }
}
