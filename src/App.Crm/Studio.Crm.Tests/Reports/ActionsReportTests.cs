namespace Studio.Crm.Tests.Reports;

/// <summary>The actions are of long ago, so they are written straight into the table.</summary>
public sealed class ActionsReportTests(TestDatabase database) : IAsyncLifetime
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

    /// <summary>In March 2025 Poland is one hour ahead of UTC until the 30th, and then two.</summary>
    [Fact]
    public async Task EachKindIsCountedInTheDaysOfPoland()
    {
        var company = await _anna.AddCompanyAsync();
        await AddAsync(_anna, "call", company, "2025-02-28 22:59:59Z");
        await AddAsync(_anna, "call", company, "2025-02-28 23:00:00Z");
        await AddAsync(_anna, "call", company, "2025-03-10 10:00:00Z");
        await AddAsync(_anna, "email", company, "2025-03-10 10:00:00Z");
        await AddAsync(_anna, "meeting", await _anna.AddCompanyAsync(), "2025-03-31 21:59:59Z");
        await AddAsync(_anna, "call", company, "2025-03-31 22:00:00Z");

        Assert.Equal("2 1 1 4 1 2", await RowAsync(_anna, _anna, "2025-03-01", "2025-03-31"));
        Assert.Equal("1 1 0 2 0 1", await RowAsync(_anna, _anna, "2025-03-10", "2025-03-10"));
    }

    [Theory]
    [InlineData("2025-03-01", "2025-03-31", "2025-02-01", "2025-01-31")] // A month after a shorter one.
    [InlineData("2025-04-07", "2025-04-13", "2025-03-31", "2025-03-30")] // A week.
    [InlineData("2025-05-06", "2025-05-06", "2025-05-05", "2025-05-04")] // A day.
    public async Task BeforeIsTheSameTimeBefore(string from, string to, string firstDayBefore, string tooEarly)
    {
        var company = await _anna.AddCompanyAsync();
        await AddAsync(_anna, "call", company, $"{firstDayBefore} 00:00 Europe/Warsaw");
        await AddAsync(_anna, "call", company, $"{tooEarly} 23:59 Europe/Warsaw");

        Assert.Equal("0 0 0 0 1 0", await RowAsync(_anna, _anna, from, to));
    }

    [Fact]
    public async Task ASalesPersonSeesOnlyTheirOwnNumbers()
    {
        var lead = await _anna.AddLeadAsync();
        // Visible to the owner of the lead on a list, but the row of the other person would show only a part of their work.
        await AddAsync(_ewa, "call", await _anna.AddCompanyAsync(), "2025-06-10 10:00Z", lead);

        Assert.Equal(
            [_anna.Id],
            await _anna.Crm.RowsAsync<Guid>("select user_id from crm_app.actions_by_person('2025-06-01', '2025-06-30')")
        );
        Assert.Equal("0 0 0 0 0 0", await RowAsync(_ewa, _piotr, "2025-06-01", "2025-06-30"));
        Assert.Equal("1 0 0 1 0 1", await RowAsync(_ewa, _ewa, "2025-06-01", "2025-06-30"));
    }

    [Fact]
    public async Task WhoDoesNotSellAnyMoreIsHereOnlyWithTheirWork()
    {
        await AddAsync(_piotr, "call", await _anna.AddCompanyAsync(), "2025-07-10 10:00Z");
        await using var admin = await database.OpenAsync("postgres");
        await admin.ActAsAsync(_ewa.Id);
        await admin.ExecuteAsync(
            "update auth.users set is_active = false where id = @piotr",
            new { piotr = _piotr.Id }
        );

        Assert.Equal("1 0 0 1 0 1", await RowAsync(_ewa, _piotr, "2025-07-01", "2025-07-31"));
        Assert.Null(await RowAsync(_ewa, _piotr, "2025-08-01", "2025-08-31"));
    }

    private async Task AddAsync(SalesPerson person, string kind, Guid company, string time, Guid? lead = null)
    {
        await using var admin = await database.OpenAsync("postgres");
        await admin.ActAsAsync(person.Id);
        await admin.ExecuteAsync(
            """
            insert into crm.sales_actions (kind, user_id, company_id, lead_id, happened_at)
            values (@kind, @person, @company, @lead, @time::timestamptz)
            """,
            new
            {
                kind,
                person = person.Id,
                company,
                lead,
                time,
            }
        );
    }

    /// <summary>Calls, e-mails, meetings, all, all before, companies.</summary>
    private static async Task<string?> RowAsync(SalesPerson asks, SalesPerson about, string from, string to) =>
        (
            await asks.Crm.RowsAsync<string>(
                """
                select concat_ws(' ', calls_count, emails_count, meetings_count, total_count, previous_count, companies_count)
                from crm_app.actions_by_person(@from::date, @to::date) where user_id = @about
                """,
                new
                {
                    from,
                    to,
                    about = about.Id,
                }
            )
        ).SingleOrDefault();
}
