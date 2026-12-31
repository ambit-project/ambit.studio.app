using Npgsql;

namespace Studio.Crm.Tests.Offers;

public sealed class OfferStatusTests(TestDatabase database) : IAsyncLifetime
{
    private SalesPerson _anna = null!;
    private NpgsqlConnection _admin = null!;

    public async ValueTask InitializeAsync()
    {
        _anna = await SalesPerson.StartAsync(database);
        _admin = await database.OpenAsync("postgres");
        await _admin.ActAsAsync(_anna.Id);
    }

    public async ValueTask DisposeAsync()
    {
        await _anna.DisposeAsync();
        await _admin.DisposeAsync();
    }

    [Fact]
    public async Task FromADraftToAWonLead()
    {
        var company = await _anna.AddCompanyAsync();
        var lead = await _anna.AddLeadAsync(company, value: 1, currency: "EUR");
        var offer = await _anna.AddOfferAsync(lead, "draft", 1500.5m);

        await _anna.OfferAsync("offer_approve", offer);
        Assert.Equal("approved 1500.50", await _anna.OfferStateAsync(offer));
        Assert.Equal("new", await _anna.StageAsync(lead));

        await _anna.OfferAsync("offer_mark_sent", offer);
        Assert.Equal("sent 1500.50", await _anna.OfferStateAsync(offer));
        Assert.Equal("offer", await _anna.StageAsync(lead));

        // The lead may get another value and currency in the meantime.
        await _anna.Crm.ChangeAsync(
            "crm_app.lead_update",
            new
            {
                id = lead,
                title = "Changed",
                estimated_value = 7m,
                currency_code = "PLN",
                row_version = await _anna.VersionAsync("leads", lead),
            }
        );
        await _anna.OfferAsync("offer_win", offer);

        Assert.Equal("won 1500.50", await _anna.OfferStateAsync(offer));
        Assert.Equal(
            "won 1500.5 EUR",
            await _anna.Crm.OneAsync<string>(
                "select concat_ws(' ', stage, trim_scale(estimated_value), currency_code) from crm_app.leads where id = @lead",
                new { lead }
            )
        );
        Assert.Single(
            await _anna.Crm.RowsAsync<string>("select name from crm_app.clients where id = @company", new { company })
        );
        Assert.Equal(
            ["draft", "approved", "sent", "won"],
            await _anna.Crm.RowsAsync<string>(
                """
                select after ->> 'status' from crm_app.offer_changes
                where offer_id = @offer and after ? 'status' order by id
                """,
                new { offer }
            )
        );
    }

    [Theory]
    [InlineData("draft", "offer_reopen", "offer_send", "offer_mark_sent", "offer_win", "offer_lose")]
    [InlineData("approved", "offer_approve", "offer_change", "offer_delete", "offer_win", "offer_lose")]
    [InlineData(
        "sent",
        "offer_approve",
        "offer_change",
        "offer_delete",
        "offer_reopen",
        "offer_send",
        "offer_mark_sent"
    )]
    public async Task EachStatusAllowsOnlyItsOwnSteps(string status, params string[] refused)
    {
        var offer = await _anna.AddOfferAsync(await _anna.AddLeadAsync(), status);
        foreach (var procedure in refused)
        {
            await _anna.AssertOfferRefusedAsync("U1951", null, procedure, offer, await MoreAsync(procedure));
        }
        Assert.Equal($"{status} 100.00", await _anna.OfferStateAsync(offer));
    }

    [Fact]
    public async Task LinesChangeOnlyInADraft()
    {
        var offer = await _anna.AddOfferAsync(await _anna.AddLeadAsync(), "approved");
        var line = await _anna.Crm.OneAsync<Guid>(
            "select id from crm_app.offer_lines where offer_id = @offer",
            new { offer }
        );
        var version = await _anna.VersionAsync("offers", offer);

        await RefusedAsync(
            "offer_line_add",
            new
            {
                offer_id = offer,
                description = "x",
                quantity = 1m,
                unit_price = 1m,
                row_version = version,
            },
            "id"
        );
        await RefusedAsync(
            "offer_line_change",
            new
            {
                id = line,
                description = "x",
                quantity = 1m,
                unit_price = 1m,
                row_version = version,
            }
        );
        await RefusedAsync("offer_line_remove", new { id = line, row_version = version });

        await _anna.OfferAsync("offer_reopen", offer);
        await _anna.AddLineAsync(offer, 50);
        Assert.Equal("draft 150.00", await _anna.OfferStateAsync(offer));

        Task RefusedAsync(string procedure, object arguments, params string[] results) =>
            _anna.Crm.AssertCallRefusedAsync("U1951", null, $"crm_app.{procedure}", arguments, results);
    }

    [Fact]
    public async Task ApprovingNeedsSomethingToPayFor()
    {
        var offer = await _anna.AddOfferAsync(await _anna.AddLeadAsync());
        await _anna.AssertOfferRefusedAsync("U1952", null, "offer_approve", offer);
        await _anna.AddLineAsync(offer, 0);
        await _anna.AssertOfferRefusedAsync("U1953", null, "offer_approve", offer);
    }

    [Fact]
    public async Task AnOldOfferIsNotSentButCanBeWon()
    {
        var lead = await _anna.AddLeadAsync();
        var draft = await _anna.AddOfferAsync(lead, "draft");
        var approved = await _anna.AddOfferAsync(lead, "approved");
        var sent = await _anna.AddOfferAsync(lead, "sent");
        await _admin.ExecuteAsync(
            "update crm.offers set valid_until = crm.today() - 1 where lead_id = @lead",
            new { lead }
        );

        Assert.Equal("draft 100.00", await _anna.OfferStateAsync(draft));
        Assert.Equal("expired 100.00", await _anna.OfferStateAsync(approved));
        Assert.Equal("expired 100.00", await _anna.OfferStateAsync(sent));
        await _anna.AssertOfferRefusedAsync("U1954", null, "offer_approve", draft);
        await _anna.AssertOfferRefusedAsync("U1954", null, "offer_mark_sent", approved);
        await _anna.AssertOfferRefusedAsync("U1954", null, "offer_send", approved, SampleMail.With());
        await _anna.OfferAsync("offer_reopen", approved);

        await _anna.OfferAsync("offer_win", sent);
        Assert.Equal("won 100.00", await _anna.OfferStateAsync(sent));
    }

    [Fact]
    public async Task LosingNeedsAReasonAndLeavesTheLead()
    {
        var lead = await _anna.AddLeadAsync();
        var offer = await _anna.AddOfferAsync(lead, "sent");
        await _anna.AssertOfferRefusedAsync("U1021", "reason", "offer_lose", offer, new() { ["reason"] = " " });

        await _anna.OfferAsync("offer_lose", offer, new() { ["reason"] = "Too expensive" });

        Assert.Equal(
            "lost Too expensive",
            await _anna.Crm.OneAsync<string>(
                "select status || ' ' || lost_reason from crm_app.offers where id = @offer",
                new { offer }
            )
        );
        Assert.Equal("offer", await _anna.StageAsync(lead));
    }

    [Fact]
    public async Task AfterAWonOfferTheOthersAreNeitherSentNorWon()
    {
        var lead = await _anna.AddLeadAsync();
        var approved = await _anna.AddOfferAsync(lead, "approved");
        var sent = await _anna.AddOfferAsync(lead, "sent");
        var won = await _anna.AddOfferAsync(lead, "won");

        await _anna.AssertOfferRefusedAsync("U1911", null, "offer_mark_sent", approved);
        await _anna.AssertOfferRefusedAsync("U1911", null, "offer_send", approved, SampleMail.With());
        await _anna.AssertOfferRefusedAsync("U1911", null, "offer_win", sent);
        await _anna.Crm.AssertCallRefusedAsync(
            "U1911",
            null,
            "crm_app.offer_create",
            new { lead_id = lead, valid_until = await _anna.TodayAsync() },
            "id"
        );

        await _anna.Crm.ChangeAsync(
            "crm_app.lead_reopen",
            new { id = lead, row_version = await _anna.VersionAsync("leads", lead) }
        );
        await _anna.OfferAsync("offer_mark_sent", approved);
        await _anna.AssertOfferRefusedAsync("U1955", null, "offer_win", sent);
        Assert.Equal("won 100.00", await _anna.OfferStateAsync(won));

        await _anna.WinAsync(lead);
        // A closed lead does not keep its other offers open forever.
        await _anna.OfferAsync("offer_lose", sent, new() { ["reason"] = "Another one was chosen" });
    }

    /// <summary>The second one waits for the lead, and then it is closed.</summary>
    [Fact]
    public async Task OfTwoOffersWonAtOnceOnlyOneIs()
    {
        var token = TestContext.Current.CancellationToken;
        await using var ewa = await SalesPerson.StartAsync(database, "sales_manager");
        var lead = await _anna.AddLeadAsync();
        var first = await _anna.AddOfferAsync(lead, "sent");
        var second = await _anna.AddOfferAsync(lead, "sent");

        await using var transaction = await _anna.Crm.BeginTransactionAsync(token);
        await _anna.OfferAsync("offer_win", first);
        var waiting = ewa.AssertOfferRefusedAsync("U1911", null, "offer_win", second);
        await database.WaitUntilBlockedAsync(ewa.Crm);
        await transaction.CommitAsync(token);
        await waiting;

        Assert.Equal("sent 100.00", await _anna.OfferStateAsync(second));
    }

    [Fact]
    public async Task SomebodyElsesOfferDoesNotExist()
    {
        await using var piotr = await SalesPerson.StartAsync(database);
        await using var ewa = await SalesPerson.StartAsync(database, "sales_manager");
        var lead = await _anna.AddLeadAsync();
        var offer = await _anna.AddOfferAsync(lead, "draft");
        var version = await _anna.VersionAsync("offers", offer);
        var line = await _anna.Crm.OneAsync<Guid>(
            "select id from crm_app.offer_lines where offer_id = @offer",
            new { offer }
        );

        foreach (
            var (view, key) in new[] { ("offers", "id"), ("offer_lines", "offer_id"), ("offer_changes", "offer_id") }
        )
        {
            Assert.Empty(
                await piotr.Crm.RowsAsync<Guid>($"select {key} from crm_app.{view} where {key} = @offer", new { offer })
            );
            Assert.NotEmpty(
                await ewa.Crm.RowsAsync<Guid>($"select {key} from crm_app.{view} where {key} = @offer", new { offer })
            );
        }
        foreach (var procedure in Procedures)
        {
            await piotr.Crm.AssertCallRefusedAsync(
                "U1431",
                null,
                $"crm_app.{procedure}",
                new Dictionary<string, object?>(await MoreAsync(procedure))
                {
                    ["id"] = offer,
                    ["row_version"] = version,
                }
            );
        }
        await piotr.Crm.AssertCallRefusedAsync(
            "U1432",
            null,
            "crm_app.offer_line_remove",
            new { id = line, row_version = version }
        );
        await piotr.Crm.AssertCallRefusedAsync(
            "U1402",
            null,
            "crm_app.offer_create",
            new { lead_id = lead, valid_until = await _anna.TodayAsync() },
            "id"
        );
    }

    private static readonly string[] Procedures =
    [
        "offer_change",
        "offer_approve",
        "offer_delete",
        "offer_reopen",
        "offer_send",
        "offer_mark_sent",
        "offer_win",
        "offer_lose",
    ];

    private async Task<Dictionary<string, object?>> MoreAsync(string procedure) =>
        procedure switch
        {
            "offer_change" => new() { ["valid_until"] = await _anna.TodayAsync() },
            "offer_lose" => new() { ["reason"] = "x" },
            "offer_send" => SampleMail.With(),
            _ => [],
        };
}
