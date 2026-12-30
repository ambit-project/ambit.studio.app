using System.Globalization;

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
        var midnight = await _anna.Crm.OneAsync(
            """
            select to_char((date_trunc('day', now() at time zone 'Europe/Warsaw') + interval '1 day')
                               at time zone 'Europe/Warsaw' at time zone 'UTC', 'YYYY-MM-DD"T"HH24:MI:SS"Z"')
            """
        );
        var tomorrow = DateTime.Parse(
            midnight,
            CultureInfo.InvariantCulture,
            DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal
        );
        await _anna.PlanAsync(tomorrow.AddSeconds(-1), ("lead_id", await _anna.AddLeadAsync()));
        await _anna.PlanAsync(tomorrow);
        await _anna.PlanAsync(DateTime.UtcNow.AddDays(2));
        const string sql = """
            select concat_ws(' ', overdue_count, today_count, open_leads_count, leads_without_next_step_count)
            from crm_app.dashboard()
            """;

        Assert.Equal("2 1 2 1", await _anna.Crm.OneAsync(sql));
        // A manager has no tasks yet, but watches over the leads of everybody.
        Assert.Equal(
            "true",
            await ewa.Crm.OneAsync(
                """
                select (overdue_count + today_count = 0 and open_leads_count >= 2 and leads_without_next_step_count >= 1)::text
                from crm_app.dashboard()
                """
            )
        );
    }
}
