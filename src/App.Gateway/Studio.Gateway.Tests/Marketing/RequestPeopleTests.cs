namespace Studio.Gateway.Tests.Marketing;

/// <summary>Who may do what with whose request.</summary>
public sealed class RequestPeopleTests(TestDatabase database) : IAsyncLifetime
{
    private MarketingPerson _anna = null!;
    private MarketingPerson _piotr = null!;
    private MarketingPerson _ewa = null!;
    private MarketingPerson _iga = null!;
    private MarketingPerson _leon = null!;

    public async ValueTask InitializeAsync()
    {
        _anna = await MarketingPerson.StartAsync(database, "sales");
        _piotr = await MarketingPerson.StartAsync(database, "sales");
        _ewa = await MarketingPerson.StartAsync(database, "sales_manager");
        _iga = await MarketingPerson.StartAsync(database, "marketing");
        _leon = await MarketingPerson.StartAsync(database, "marketing");
    }

    public async ValueTask DisposeAsync()
    {
        foreach (var person in (MarketingPerson[])[_anna, _piotr, _ewa, _iga, _leon])
        {
            await person.DisposeAsync();
        }
    }

    [Theory]
    [InlineData("admin", 12)]
    [InlineData("delivery", 12)]
    [InlineData("accountant", 12)]
    [InlineData("marketing", 5)]
    [InlineData("sales", 7)]
    public async Task WithoutThePermissionNothingIsWritten(string role, int closed)
    {
        await using var person = await MarketingPerson.StartAsync(database, role);
        // Every procedure, so a new one cannot forget the question.
        var procedures = await person.Db.RowsAsync<string>(
            """
            select format('call %s.%I(%s)', p.pronamespace::regnamespace, p.proname,
                          (select string_agg('null::' || format_type(t, null), ', ')
                           from unnest(coalesce(p.proallargtypes, p.proargtypes::oid[])) t))
            from pg_proc p where p.pronamespace::regnamespace::text in ('marketing_app', 'marketing_internal') and p.prokind = 'p'
            order by p.proname
            """
        );
        string[] ofMarketing = ["request_take(", "request_submit(", "request_link_", "request_file_"];
        var refused = procedures.FindAll(procedure =>
            role switch
            {
                "marketing" => !ofMarketing.Any(procedure.Contains),
                "sales" => ofMarketing.Any(procedure.Contains),
                _ => true,
            }
        );

        Assert.Equal(12, procedures.Count);
        Assert.Equal(closed, refused.Count);
        foreach (var procedure in refused)
        {
            await person.Db.AssertRefusedAsync("U1300", procedure);
        }
    }

    [Fact]
    public async Task OnlyAManagerDecidesAboutARequestOfAnother()
    {
        var request = await _anna.OrderAsync();
        var other = await _anna.PostAsync(new() { ["title"] = "Changed" });
        await _piotr.AssertRefusedAsync("U1303", null, "update", request, other);
        await _piotr.AssertRefusedAsync("U1303", null, "cancel", request);
        await _ewa.DoAsync("update", request, other);
        await _iga.DoAsync("take", request);
        await _iga.DoAsync("submit", request, new() { ["result"] = "Text" });
        await _piotr.AssertRefusedAsync("U1303", null, "accept", request);
        await _piotr.AssertRefusedAsync("U1303", null, "return", request, new() { ["comment"] = "x" });
        await _piotr.AssertRefusedAsync("U1303", null, "cancel", request);
        Assert.Equal("in_review", await _anna.StatusAsync(request));

        await _ewa.DoAsync("return", request, new() { ["comment"] = "Better" });
        await _iga.DoAsync("submit", request, new() { ["result"] = "Text" });
        await _ewa.DoAsync("accept", request);
        await _ewa.DoAsync("cancel", await _anna.OrderAsync());

        Assert.Equal("done", await _anna.StatusAsync(request));
    }

    [Fact]
    public async Task MarketingDoesNotAcceptItsOwnWork()
    {
        var request = await _anna.OrderAsync();
        await _iga.DoAsync("take", request);
        await _iga.DoAsync("submit", request, new() { ["result"] = "Text" });

        await _iga.AssertRefusedAsync("U1300", null, "accept", request);
    }

    [Fact]
    public async Task AnotherPersonTakesTheWorkOver()
    {
        var request = await _anna.OrderAsync();
        await _iga.DoAsync("take", request);
        await _leon.AssertRefusedAsync("U1303", null, "submit", request, new() { ["result"] = "Text" });

        await _leon.DoAsync("take", request);

        Assert.Equal(
            $"in_progress > in_progress by {_leon.Id}",
            await _anna.Db.OneAsync<string>(
                """
                select from_status || ' > ' || to_status || ' by ' || actor_id from marketing_app.request_status_history
                where request_id = @request order by id desc limit 1
                """,
                new { request }
            )
        );
        Assert.Equal(
            $"{_iga.Id} > {_leon.Id}",
            await _anna.Db.OneAsync<string>(
                """
                select concat_ws(' > ', before ->> 'assignee_id', after ->> 'assignee_id') from marketing_app.request_changes
                where request_id = @request order by id desc limit 1
                """,
                new { request }
            )
        );
        await _iga.AssertRefusedAsync("U1303", null, "submit", request, new() { ["result"] = "Text" });
        await _leon.DoAsync("submit", request, new() { ["result"] = "Text" });
    }

    [Fact]
    public async Task TakingItAgainLeavesNoTrace()
    {
        var request = await _anna.OrderAsync();
        await _iga.DoAsync("take", request);
        var version = await _iga.VersionAsync(request);

        await _iga.DoAsync("take", request);

        Assert.Equal(version, await _iga.VersionAsync(request));
    }

    [Fact]
    public async Task OfTwoPeopleWhoTakeARequestTheSecondIsRefused()
    {
        var request = await _anna.OrderAsync();
        var seen = new { id = request, row_version = await _anna.VersionAsync(request) };
        await using var transaction = await _iga.Db.BeginTransactionAsync(TestContext.Current.CancellationToken);
        await _iga.Db.ChangeAsync("marketing_app.request_take", seen);

        var second = _leon.Db.AssertCallRefusedAsync("U1901", null, "marketing_app.request_take", seen);
        await database.WaitUntilBlockedAsync(_leon.Db);
        await transaction.CommitAsync(TestContext.Current.CancellationToken);
        await second;

        Assert.Equal(
            _iga.Id,
            await _anna.Db.OneAsync<Guid>(
                "select assignee_id from marketing_app.requests where id = @request",
                new { request }
            )
        );
    }

    /// <summary>What counts is the person and the permission, not the role.</summary>
    [Fact]
    public async Task SomebodyWithBothRolesDoesEverything()
    {
        await using var ola = await MarketingPerson.StartAsync(database, "sales", "marketing");
        var request = await ola.OrderAsync();

        await ola.DoAsync("take", request);
        await ola.DoAsync("submit", request, new() { ["result"] = "Text" });
        await ola.DoAsync("accept", request);

        Assert.Equal("done", await ola.StatusAsync(request));
    }
}
