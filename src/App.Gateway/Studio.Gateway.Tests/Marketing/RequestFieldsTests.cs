namespace Studio.Gateway.Tests.Marketing;

/// <summary>What a request has to have, and how it is found.</summary>
public sealed class RequestFieldsTests(TestDatabase database) : IAsyncLifetime
{
    private MarketingPerson _anna = null!;
    private MarketingPerson _iga = null!;

    public async ValueTask InitializeAsync()
    {
        _anna = await MarketingPerson.StartAsync(database, "sales");
        _iga = await MarketingPerson.StartAsync(database, "marketing");
    }

    public async ValueTask DisposeAsync()
    {
        await _anna.DisposeAsync();
        await _iga.DisposeAsync();
    }

    [Theory]
    [InlineData("U1001", "title", "  ")]
    [InlineData("U1091", "kind", "poster")]
    [InlineData("U1091", "kind", null)]
    [InlineData("U1092", "channel", null)]
    [InlineData("U1092", "channel", "radio")]
    [InlineData("U1001", "due_on", null)]
    public async Task AWrongFieldIsRefusedAtThatField(string code, string field, string? value)
    {
        var fields = await _anna.PostAsync(new() { [field] = value });
        var request = await _anna.OrderAsync();

        await _anna.Db.AssertCallRefusedAsync(code, field, "marketing_app.request_create", fields, "id");
        await _anna.AssertRefusedAsync(code, field, "update", request, fields);
    }

    [Fact]
    public async Task OnlyAPostHasAChannel()
    {
        await _anna.OrderAsync(new() { ["kind"] = "campaign", ["channel"] = null });
        await _anna.Db.AssertCallRefusedAsync(
            "U1092",
            "channel",
            "marketing_app.request_create",
            await _anna.PostAsync(new() { ["kind"] = "campaign" }),
            "id"
        );
    }

    [Fact]
    public async Task ADayThatHasPassedCannotBeChosenButMayStay()
    {
        var yesterday = (await _anna.TodayAsync()).AddDays(-1);
        var fields = await _anna.PostAsync(new() { ["due_on"] = yesterday });
        var request = await _anna.OrderAsync();
        await _anna.Db.AssertCallRefusedAsync("U1093", "due_on", "marketing_app.request_create", fields, "id");
        await _anna.AssertRefusedAsync("U1093", "due_on", "update", request, fields);

        await using var admin = await database.OpenAsync("postgres");
        await admin.ActAsAsync(_anna.Id);
        await admin.ExecuteAsync(
            "update marketing.requests set due_on = @yesterday where id = @request",
            new { yesterday, request }
        );
        await _anna.DoAsync(
            "update",
            request,
            await _anna.PostAsync(new() { ["due_on"] = yesterday, ["title"] = "Late" })
        );

        Assert.Equal(
            "Late true",
            await _anna.Db.OneAsync<string>(
                "select title || ' ' || is_late from marketing_app.requests where id = @request",
                new { request }
            )
        );
        await _anna.DoAsync("cancel", request);
        Assert.False(
            await _anna.Db.OneAsync<bool>(
                "select is_late from marketing_app.requests where id = @request",
                new { request }
            )
        );
    }

    [Fact]
    public async Task WorkHasAResultAndAReturnHasAComment()
    {
        var request = await _anna.OrderAsync();
        await _iga.DoAsync("take", request);
        await _iga.AssertRefusedAsync("U1001", "result", "submit", request, new() { ["result"] = " " });
        await _iga.DoAsync("submit", request, new() { ["result"] = "Text" });
        await _anna.AssertRefusedAsync("U1001", "comment", "return", request, new() { ["comment"] = "" });
        Assert.Equal("in_review", await _anna.StatusAsync(request));
    }

    [Fact]
    public async Task AnUnknownOrOldRequestIsRefused()
    {
        await _iga.Db.AssertCallRefusedAsync(
            "U1451",
            null,
            "marketing_app.request_take",
            new { id = Guid.NewGuid(), row_version = 1L }
        );
        var request = await _anna.OrderAsync();
        var old = await _anna.VersionAsync(request);
        await _anna.DoAsync("update", request, await _anna.PostAsync(new() { ["title"] = "New" }));
        await _anna.Db.AssertCallRefusedAsync(
            "U1901",
            null,
            "marketing_app.request_cancel",
            new { id = request, row_version = old }
        );
    }

    [Fact]
    public async Task SavingWithoutAChangeLeavesNoTrace()
    {
        var request = await _anna.OrderAsync();
        var version = await _anna.VersionAsync(request);
        await _anna.DoAsync("update", request, await _anna.PostAsync());
        Assert.Equal(version, await _anna.VersionAsync(request));
    }

    [Fact]
    public async Task TheListAndTheCountFindTheSame()
    {
        var phrase = $"100% {Guid.NewGuid():N}";
        await _anna.OrderAsync(new() { ["title"] = phrase });
        await _anna.OrderAsync(
            new()
            {
                ["title"] = phrase,
                ["kind"] = "campaign",
                ["channel"] = null,
            }
        );
        await _iga.DoAsync("take", await _anna.OrderAsync(new() { ["title"] = phrase }));

        await AssertFoundAsync(3, "true", "p_ordered_by => @anna");
        await AssertFoundAsync(2, "status = 'new'", "p_status => 'new'");
        await AssertFoundAsync(1, "kind = 'campaign'", "p_kind => 'campaign'");
        await AssertFoundAsync(1, "assignee_id = @iga", "p_assignee_id => @iga");
        await AssertFoundAsync(0, "status = 'done'", "p_status => 'done'");

        async Task AssertFoundAsync(int expected, string where, string argument)
        {
            var sought = new
            {
                phrase,
                anna = _anna.Id,
                iga = _iga.Id,
            };
            Assert.Equal(
                expected,
                await _iga.Db.OneAsync<long>(
                    $"select count(*) from marketing_app.requests where title = @phrase and {where}",
                    sought
                )
            );
            Assert.Equal(
                expected,
                await _iga.Db.OneAsync<long>(
                    $"select total from marketing_app.requests_count(p_q => @phrase, {argument})",
                    sought
                )
            );
        }
    }
}
