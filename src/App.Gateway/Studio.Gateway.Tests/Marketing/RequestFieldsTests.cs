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
        var fields = await _anna.PostAsync((field, value));
        var request = await _anna.OrderAsync();

        await _anna.Db.AssertCallRefusedAsync(code, field, "marketing_app.request_create", [("id", null), .. fields]);
        await _anna.AssertRefusedAsync(code, field, "update", request, fields);
    }

    [Fact]
    public async Task OnlyAPostHasAChannel()
    {
        await _anna.OrderAsync(("kind", "campaign"), ("channel", null));
        await _anna.Db.AssertCallRefusedAsync(
            "U1092",
            "channel",
            "marketing_app.request_create",
            [("id", null), .. await _anna.PostAsync(("kind", "campaign"))]
        );
    }

    [Fact]
    public async Task ADayThatHasPassedCannotBeChosenButMayStay()
    {
        var yesterday = (await _anna.TodayAsync()).AddDays(-1);
        var fields = await _anna.PostAsync(("due_on", yesterday));
        var request = await _anna.OrderAsync();
        await _anna.Db.AssertCallRefusedAsync(
            "U1093",
            "due_on",
            "marketing_app.request_create",
            [("id", null), .. fields]
        );
        await _anna.AssertRefusedAsync("U1093", "due_on", "update", request, fields);

        await using var admin = await database.OpenAsync("postgres");
        await admin.ActAsAsync(_anna.Id);
        await admin.ExecuteAsync($"update marketing.requests set due_on = '{yesterday:O}' where id = '{request}'");
        await _anna.DoAsync("update", request, [.. await _anna.PostAsync(("due_on", yesterday), ("title", "Late"))]);

        Assert.Equal(
            "Late true",
            await _anna.Db.OneAsync(
                $"select title || ' ' || is_late from marketing_app.requests where id = '{request}'"
            )
        );
        await _anna.DoAsync("cancel", request);
        Assert.Equal(
            "false",
            await _anna.Db.OneAsync($"select is_late::text from marketing_app.requests where id = '{request}'")
        );
    }

    [Fact]
    public async Task WorkHasAResultAndAReturnHasAComment()
    {
        var request = await _anna.OrderAsync();
        await _iga.DoAsync("take", request);
        await _iga.AssertRefusedAsync("U1001", "result", "submit", request, ("result", " "));
        await _iga.DoAsync("submit", request, ("result", "Text"));
        await _anna.AssertRefusedAsync("U1001", "comment", "return", request, ("comment", ""));
        Assert.Equal("in_review", await _anna.StatusAsync(request));
    }

    [Fact]
    public async Task AnUnknownOrOldRequestIsRefused()
    {
        await _iga.Db.AssertCallRefusedAsync(
            "U1451",
            null,
            "marketing_app.request_take",
            ("id", Guid.NewGuid()),
            ("row_version", 1L)
        );
        var request = await _anna.OrderAsync();
        var old = await _anna.KeyAsync(request);
        await _anna.DoAsync("update", request, await _anna.PostAsync(("title", "New")));
        await _anna.Db.AssertCallRefusedAsync("U1901", null, "marketing_app.request_cancel", old);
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
        await _anna.OrderAsync(("title", phrase));
        await _anna.OrderAsync(("title", phrase), ("kind", "campaign"), ("channel", null));
        await _iga.DoAsync("take", await _anna.OrderAsync(("title", phrase)));

        await AssertFoundAsync(3, "true", $"p_ordered_by => '{_anna.Id}'");
        await AssertFoundAsync(2, "status = 'new'", "p_status => 'new'");
        await AssertFoundAsync(1, "kind = 'campaign'", "p_kind => 'campaign'");
        await AssertFoundAsync(1, $"assignee_id = '{_iga.Id}'", $"p_assignee_id => '{_iga.Id}'");
        await AssertFoundAsync(0, "status = 'done'", "p_status => 'done'");

        async Task AssertFoundAsync(int expected, string where, string argument)
        {
            Assert.Equal(
                $"{expected}",
                await _iga.Db.OneAsync(
                    $"select count(*)::text from marketing_app.requests where title = '{phrase}' and {where}"
                )
            );
            Assert.Equal(
                $"{expected}",
                await _iga.Db.OneAsync(
                    $"select total::text from marketing_app.requests_count(p_q => '{phrase}', {argument})"
                )
            );
        }
    }
}
