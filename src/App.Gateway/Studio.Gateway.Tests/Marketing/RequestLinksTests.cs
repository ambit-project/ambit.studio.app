namespace Studio.Gateway.Tests.Marketing;

/// <summary>Links to what came out of a request.</summary>
public sealed class RequestLinksTests(TestDatabase database) : IAsyncLifetime
{
    private const string Address = "https://example.com/post";

    private MarketingPerson _anna = null!;
    private MarketingPerson _iga = null!;
    private MarketingPerson _leon = null!;

    public async ValueTask InitializeAsync()
    {
        _anna = await MarketingPerson.StartAsync(database, "sales");
        _iga = await MarketingPerson.StartAsync(database, "marketing");
        _leon = await MarketingPerson.StartAsync(database, "marketing");
    }

    public async ValueTask DisposeAsync()
    {
        await _anna.DisposeAsync();
        await _iga.DisposeAsync();
        await _leon.DisposeAsync();
    }

    [Theory]
    [InlineData("  https://example.com/post?a=1&b=%20x#top ", "https://example.com/post?a=1&b=%20x#top")]
    [InlineData("HTTP://Example.COM:8080/A", "http://example.com:8080/A")]
    [InlineData("https://example.com", "https://example.com")]
    [InlineData("https://example.com?q=a@b", "https://example.com?q=a@b")]
    [InlineData("https://example.com/@acme/post", "https://example.com/@acme/post")]
    [InlineData("https://zażółć.example/gęś", "https://zażółć.example/gęś")]
    public async Task AnAddressIsSaved(string typed, string saved)
    {
        var request = await _iga.WorkAsync(_anna);
        await AddAsync(request, typed);
        Assert.Equal([$"{saved} Post"], await LinksAsync(request));
    }

    [Theory]
    [InlineData("javascript:alert(1)")]
    [InlineData("JavaScript://example.com/%0aalert(1)")]
    [InlineData("data:text/html,<b>x</b>")]
    [InlineData("ftp://example.com")]
    [InlineData("example.com/post")]
    [InlineData("//example.com")]
    [InlineData("https://")]
    [InlineData("https:///post")]
    [InlineData("https:example.com")]
    [InlineData("https://anna@example.com")]
    [InlineData("https://anna:secret@example.com/post")]
    [InlineData("https://example.com:secret@other.example")]
    [InlineData(@"https://example.com\@other.example")]
    [InlineData("https://example.com%40other.example")]
    [InlineData("https://example.com:port")]
    [InlineData("https://example.com/a b")]
    [InlineData("https://example.com/a\nb")]
    [InlineData("java\nscript:alert(1)")]
    [InlineData("see https://example.com")]
    public async Task AWrongAddressIsRefusedAtItsField(string typed)
    {
        var request = await _iga.WorkAsync(_anna);
        await AssertAddRefusedAsync("U1094", "address", _iga, request, typed);
        Assert.Empty(await LinksAsync(request));
    }

    [Fact]
    public async Task TheFieldsAreChecked()
    {
        var request = await _iga.WorkAsync(_anna);
        await AssertAddRefusedAsync("U1001", "address", _iga, request, " ");
        await AssertAddRefusedAsync("U1001", "label", _iga, request, label: " ");
        await AssertAddRefusedAsync("U1002", "label", _iga, request, label: new string('x', 201));
        await AssertAddRefusedAsync("U1002", "address", _iga, request, $"{Address}/{new string('x', 2000)}");
        await AssertAddRefusedAsync("U1451", null, _iga, Guid.CreateVersion7());

        // Longer than an index of PostgreSQL would take.
        var random = string.Concat(Enumerable.Range(0, 60).Select(_ => Guid.NewGuid().ToString("N")));
        await AddAsync(request, $"{Address}/{random}");
    }

    [Fact]
    public async Task OneRequestHasAnAddressOnlyOnce()
    {
        var request = await _iga.WorkAsync(_anna);
        await AddAsync(request, Address);
        await AssertAddRefusedAsync("U1902", "address", _iga, request, "HTTPS://EXAMPLE.com/post");
        await AddAsync(request, $"{Address}/2");
        await AddAsync(await _iga.WorkAsync(_anna), Address);
    }

    [Theory]
    [InlineData("new", "U1971")]
    [InlineData("in_review", "U1971")]
    [InlineData("cancelled", "U1971")]
    [InlineData("in_progress", null)]
    [InlineData("done", null)]
    public async Task OnlyDuringTheWorkAndWhenItIsDone(string state, string? refusal)
    {
        var request = await _iga.WorkAsync(_anna, state);
        if (refusal is not null)
        {
            await AssertAddRefusedAsync(refusal, null, _iga, request);
            return;
        }
        foreach (var other in (MarketingPerson[])[_leon, _anna])
        {
            await AssertAddRefusedAsync(other == _anna ? "U1300" : "U1303", null, other, request);
        }
        var link = await AddAsync(request, Address);
        await AssertDeleteRefusedAsync("U1303", _leon, link);
        await AssertDeleteRefusedAsync("U1300", _anna, link);

        await _iga.Db.CallAsync("marketing_app.request_link_delete", new { id = link });

        Assert.Empty(await LinksAsync(request));
        await AssertDeleteRefusedAsync("U1452", _iga, link);
    }

    [Fact]
    public async Task WhatWasAcceptedStays()
    {
        var request = await _iga.WorkAsync(_anna);
        var link = await AddAsync(request, Address);
        await _iga.DoAsync("submit", request, new() { ["result"] = "Text" });
        await AssertDeleteRefusedAsync("U1971", _iga, link);
        await _anna.DoAsync("accept", request);

        await AssertDeleteRefusedAsync("U1973", _iga, link);
        var later = await AddAsync(request, $"{Address}/later");
        await _iga.Db.CallAsync("marketing_app.request_link_delete", new { id = later });

        Assert.Equal([$"{Address} Post"], await LinksAsync(request));
    }

    [Fact]
    public async Task TheHistoryKeepsWhatWasDeleted()
    {
        var request = await _iga.WorkAsync(_anna);
        var link = await AddAsync(request, Address);
        await _iga.Db.CallAsync("marketing_app.request_link_delete", new { id = link });

        Assert.Equal(
            [
                $$"""{} > {"label": "Post", "address": "{{Address}}"} by {{_iga.Id}}""",
                $$"""{"label": "Post", "address": "{{Address}}"} > {} by {{_iga.Id}}""",
            ],
            await _anna.Db.RowsAsync<string>(
                """
                select before::text || ' > ' || after::text || ' by ' || actor_id from marketing_app.request_changes
                where request_id = @request and (before ? 'address' or after ? 'address') order by id
                """,
                new { request }
            )
        );
    }

    private Task<Guid> AddAsync(Guid request, string address) =>
        _iga.Db.CreateAsync("marketing_app.request_link_add", Link(request, address));

    private static object Link(Guid request, string address, string label = "Post") =>
        new
        {
            request_id = request,
            address,
            label,
        };

    private static Task AssertAddRefusedAsync(
        string code,
        string? column,
        MarketingPerson person,
        Guid request,
        string address = Address,
        string label = "Post"
    ) =>
        person.Db.AssertCallRefusedAsync(
            code,
            column,
            "marketing_app.request_link_add",
            Link(request, address, label),
            "id"
        );

    private static Task AssertDeleteRefusedAsync(string code, MarketingPerson person, Guid id) =>
        person.Db.AssertCallRefusedAsync(code, null, "marketing_app.request_link_delete", new { id });

    private Task<List<string>> LinksAsync(Guid request) =>
        _anna.Db.RowsAsync<string>(
            "select address || ' ' || label from marketing_app.request_links where request_id = @request order by id",
            new { request }
        );
}
