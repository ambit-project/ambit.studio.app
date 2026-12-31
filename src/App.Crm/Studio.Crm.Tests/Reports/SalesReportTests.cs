namespace Studio.Crm.Tests.Reports;

/// <summary>Each test has people of its own, and a sales person sees only their sales, so others do not disturb.</summary>
public sealed class SalesReportTests(TestDatabase database) : IAsyncLifetime
{
    private SalesPerson _anna = null!;

    public async ValueTask InitializeAsync() => _anna = await SalesPerson.StartAsync(database);

    public ValueTask DisposeAsync() => _anna.DisposeAsync();

    /// <summary>The procedures use the clock, so the past needs the superuser.</summary>
    private async Task SellAsync(decimal value, string closedAt, string currency = "PLN")
    {
        var lead = await _anna.AddLeadAsync(value: value, currency: currency);
        await _anna.WinAsync(lead);
        await using var admin = await database.OpenAsync("postgres");
        await admin.ActAsAsync(_anna.Id);
        await admin.ExecuteAsync(
            "update crm.leads set closed_at = @closedAt::timestamptz where id = @lead",
            new { closedAt, lead }
        );
    }

    private Task<List<string>> ReportAsync(int year, string columns, string currency = "PLN") =>
        _anna.Crm.RowsAsync<string>(
            $"select concat_ws(' ', to_char(month, 'MM'), {columns}) from crm_app.sales_by_month(@year, @currency)",
            new { year, currency }
        );

    [Fact]
    public async Task EachMonthIsComparedWithTheOneBefore()
    {
        await SellAsync(300, "2024-11-15 12:00+01");
        await SellAsync(600, "2024-12-15 12:00+01");
        await SellAsync(900, "2025-01-10 12:00+01");
        await SellAsync(450, "2025-02-10 12:00+01");
        await SellAsync(50, "2025-04-10 12:00+02");
        await SellAsync(50, "2025-04-20 12:00+02");
        await SellAsync(7777, "2025-02-10 12:00+01", "EUR");

        var months = await ReportAsync(
            2025,
            "won_count, trim_scale(won_value), trim_scale(previous_value), trim_scale(change), "
                + "coalesce(change_percent::text, '-'), trim_scale(year_to_date), average_3_months"
        );

        Assert.Equal(12, months.Count);
        Assert.Equal(
            [
                "01 1 900 600 300 50.0 900 600.00",
                "02 1 450 900 -450 -50.0 1350 650.00",
                "03 0 0 450 -450 -100.0 1350 450.00",
                "04 2 100 0 100 - 1450 183.33",
                "05 0 0 100 -100 -100.0 1450 33.33",
            ],
            months[..5]
        );
        Assert.Equal("02 7777", (await ReportAsync(2025, "trim_scale(won_value)", "EUR"))[1]);
        // The report leads to a list with these filters.
        Assert.Equal(
            2,
            await _anna.Crm.OneAsync<long>(
                """
                select total from crm_app.leads_count(p_stage => 'won', p_currency_code => 'PLN',
                    p_closed_at_from => '2025-04-01 00:00+02', p_closed_at_to => '2025-05-01 00:00+02')
                """
            )
        );
    }

    [Fact]
    public async Task ASaleBelongsToItsMonthInPoland()
    {
        await SellAsync(1, "2024-12-31 22:59:59+00");
        await SellAsync(20, "2024-12-31 23:00:00+00");
        // In summer the month starts two hours before UTC.
        await SellAsync(300, "2025-06-30 22:00:00+00");

        Assert.Equal("12 1", (await ReportAsync(2024, "trim_scale(won_value)"))[11]);
        var months = await ReportAsync(2025, "trim_scale(won_value)");
        Assert.Equal(["01 20", "06 0", "07 300"], [months[0], months[5], months[6]]);
    }

    [Fact]
    public async Task ALeadOpenedAgainIsNotASale()
    {
        var lead = await _anna.AddLeadAsync(value: 500);
        await _anna.WinAsync(lead);
        const string total = """
            select sum(won_value)
            from crm_app.sales_by_month(extract(year from now() at time zone 'Europe/Warsaw')::integer)
            """;
        Assert.Equal(500, await _anna.Crm.OneAsync<decimal>(total));

        await _anna.Crm.ChangeAsync(
            "crm_app.lead_reopen",
            new { id = lead, row_version = await _anna.VersionAsync("leads", lead) }
        );

        Assert.Equal(0, await _anna.Crm.OneAsync<decimal>(total));
    }

    [Fact]
    public async Task TheReportEndsWithTheCurrentMonth()
    {
        Assert.Equal(
            "f 1",
            await _anna.Crm.OneAsync<string>(
                """
                with today as (select now() at time zone 'Europe/Warsaw' as now)
                select concat_ws(' ', (array_agg(is_finished order by month desc))[1],
                                 count(*) filter (where month = date_trunc('month', t.now)))
                from today t, crm_app.sales_by_month(extract(year from t.now)::integer)
                """
            )
        );
        Assert.Empty(await ReportAsync(2100, "won_count"));
        Assert.Equal(12, (await ReportAsync(int.MinValue + 1, "won_count")).Count);
    }

    [Fact]
    public async Task AManagerSeesTheWholeCompanyAndOthersOnlyTheirSales()
    {
        await using var piotr = await SalesPerson.StartAsync(database);
        await using var ewa = await SalesPerson.StartAsync(database, "sales_manager");
        // A year of its own, because the manager sees the sales of all tests.
        await SellAsync(100, "2011-03-10 12:00+01");
        const string march = "select won_count from crm_app.sales_by_month(2011) where month = '2011-03-01'";

        Assert.Equal(0, await piotr.Crm.OneAsync<long>(march));
        Assert.Equal(1, await ewa.Crm.OneAsync<long>(march));
    }
}
