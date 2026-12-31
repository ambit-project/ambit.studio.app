namespace Studio.Crm.Tests.Offers;

public sealed class DraftOffersTests(TestDatabase database) : IAsyncLifetime
{
    private SalesPerson _anna = null!;

    public async ValueTask InitializeAsync() => _anna = await SalesPerson.StartAsync(database);

    public ValueTask DisposeAsync() => _anna.DisposeAsync();

    [Fact]
    public async Task ANewOfferHasANumberAndTheCurrencyOfItsLead()
    {
        var lead = await _anna.AddLeadAsync(currency: "EUR");
        var first = await _anna.AddOfferAsync(lead);
        await _anna.AddOfferAsync(lead);

        var numbers = await _anna.Crm.RowsAsync<string>(
            "select number || ' ' || currency_code || ' ' || status from crm_app.offers where lead_id = @lead order by id",
            new { lead }
        );
        Assert.Equal(2, numbers.Distinct().Count());
        Assert.All(numbers, number => Assert.Matches(@"^OF-20\d\d-\d{4,} EUR draft$", number));
        Assert.Equal("draft 0.00", await _anna.OfferStateAsync(first));
    }

    /// <summary>The second one waits for the first and gets the next number, also when the first gives up.</summary>
    [Fact]
    public async Task TwoOffersAtOnceGetDifferentNumbers()
    {
        var token = TestContext.Current.CancellationToken;
        await using var piotr = await SalesPerson.StartAsync(database);
        var (his, hers) = (await piotr.AddLeadAsync(), await _anna.AddLeadAsync());
        await using var transaction = await _anna.Crm.BeginTransactionAsync(token);
        var first = await _anna.AddOfferAsync(hers);

        var waiting = piotr.AddOfferAsync(his);
        await database.WaitUntilBlockedAsync(piotr.Crm);
        await transaction.CommitAsync(token);
        var second = await waiting;

        Assert.NotEqual(
            await _anna.Crm.OneAsync<string>("select number from crm_app.offers where id = @first", new { first }),
            await piotr.Crm.OneAsync<string>("select number from crm_app.offers where id = @second", new { second })
        );
    }

    [Fact]
    public async Task TheDatabaseCountsTheSum()
    {
        var offer = await _anna.AddOfferAsync(await _anna.AddLeadAsync());
        var line = await _anna.AddLineAsync(offer, 0.3333m, 3);
        await _anna.AddLineAsync(offer, 1000.5m, 2);
        Assert.Equal("draft 2002.00", await _anna.OfferStateAsync(offer));

        await ChangeAsync(line, offer, 10, 1.5m);
        Assert.Equal("draft 2016.00", await _anna.OfferStateAsync(offer));
        Assert.Equal(
            ["1 Hosting 10 1.5 15", "2 A page 2 1000.5 2001"],
            await _anna.Crm.RowsAsync<string>(
                """
                select concat_ws(' ', position, description, trim_scale(quantity), trim_scale(unit_price), trim_scale(net))
                from crm_app.offer_lines where offer_id = @offer order by position
                """,
                new { offer }
            )
        );

        await RemoveAsync(line, offer);
        Assert.Equal("draft 2001.00", await _anna.OfferStateAsync(offer));
    }

    [Theory]
    [InlineData("U1001", "description", " ", "1", "1")]
    [InlineData("U1081", "quantity", "x", "0", "1")]
    [InlineData("U1081", "quantity", "x", "1000000", "1")]
    [InlineData("U1081", "quantity", "x", "0.0001", "1")]
    [InlineData("U1082", "unit_price", "x", "1", "-1")]
    [InlineData("U1082", "unit_price", "x", "1", "0.00001")]
    public async Task ALineNeedsGoodValues(string code, string column, string text, string quantity, string price)
    {
        var offer = await _anna.AddOfferAsync(await _anna.AddLeadAsync(), "draft");
        var culture = System.Globalization.CultureInfo.InvariantCulture;

        await _anna.Crm.AssertCallRefusedAsync(
            code,
            column,
            "crm_app.offer_line_add",
            new
            {
                offer_id = offer,
                description = text,
                quantity = decimal.Parse(quantity, culture),
                unit_price = decimal.Parse(price, culture),
                row_version = await _anna.VersionAsync("offers", offer),
            },
            "id"
        );

        Assert.Equal("draft 100.00", await _anna.OfferStateAsync(offer));
    }

    [Fact]
    public async Task AnOfferIsValidFromTodayToAYearFromNow()
    {
        var today = await _anna.TodayAsync();
        var lead = await _anna.AddLeadAsync();
        foreach (var day in (DateOnly?[])[null, today.AddDays(-1), today.AddYears(1).AddDays(1)])
        {
            await _anna.Crm.AssertCallRefusedAsync(
                "U1083",
                "valid_until",
                "crm_app.offer_create",
                new { lead_id = lead, valid_until = day },
                "id"
            );
        }
        var offer = await _anna.AddOfferAsync(lead);
        await _anna.AssertOfferRefusedAsync(
            "U1083",
            "valid_until",
            "offer_change",
            offer,
            new() { ["valid_until"] = today.AddDays(-1) }
        );

        await _anna.OfferAsync("offer_change", offer, new() { ["valid_until"] = today });

        Assert.Equal(
            today,
            await _anna.Crm.OneAsync<DateOnly>(
                "select valid_until from crm_app.offers where id = @offer",
                new { offer }
            )
        );
    }

    [Fact]
    public async Task ADraftCanBeDeletedWithItsLines()
    {
        var offer = await _anna.AddOfferAsync(await _anna.AddLeadAsync(), "draft");

        await _anna.OfferAsync("offer_delete", offer);

        Assert.Empty(
            await _anna.Crm.RowsAsync<string>("select number from crm_app.offers where id = @offer", new { offer })
        );
        await using var admin = await database.OpenAsync("postgres");
        Assert.Empty(
            await admin.RowsAsync<Guid>("select id from crm.offer_lines where offer_id = @offer", new { offer })
        );
    }

    [Fact]
    public async Task AnOldVersionChangesNothing()
    {
        var offer = await _anna.AddOfferAsync(await _anna.AddLeadAsync());
        var old = await _anna.VersionAsync("offers", offer);
        var line = await _anna.AddLineAsync(offer, 100);

        await RefusedAsync(
            "offer_change",
            new
            {
                id = offer,
                row_version = old,
                valid_until = await _anna.TodayAsync(),
            }
        );
        await RefusedAsync("offer_approve", new { id = offer, row_version = old });
        await RefusedAsync("offer_delete", new { id = offer, row_version = old });
        await RefusedAsync(
            "offer_line_change",
            new
            {
                id = line,
                row_version = old,
                description = "x",
                quantity = 1m,
                unit_price = 1m,
            }
        );
        await RefusedAsync("offer_line_remove", new { id = line, row_version = old });
        await RefusedAsync(
            "offer_line_add",
            new
            {
                offer_id = offer,
                row_version = old,
                description = "x",
                quantity = 1m,
                unit_price = 1m,
            },
            "id"
        );
        Assert.Equal("draft 100.00", await _anna.OfferStateAsync(offer));

        Task RefusedAsync(string procedure, object arguments, params string[] results) =>
            _anna.Crm.AssertCallRefusedAsync("U1901", null, $"crm_app.{procedure}", arguments, results);
    }

    private async Task ChangeAsync(Guid line, Guid offer, decimal quantity, decimal price) =>
        await _anna.Crm.ChangeAsync(
            "crm_app.offer_line_change",
            new
            {
                id = line,
                description = " Hosting ",
                quantity,
                unit_price = price,
                row_version = await _anna.VersionAsync("offers", offer),
            }
        );

    private async Task RemoveAsync(Guid line, Guid offer) =>
        await _anna.Crm.ChangeAsync(
            "crm_app.offer_line_remove",
            new { id = line, row_version = await _anna.VersionAsync("offers", offer) }
        );
}
