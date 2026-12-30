namespace App.SqlContract.Tests;

public sealed class ListTests(Shop shop) : IAsyncLifetime
{
    private ShopService _service = null!;

    public async ValueTask InitializeAsync() => _service = await shop.StartAsync();

    public ValueTask DisposeAsync() => _service.DisposeAsync();

    [Fact]
    public async Task ARowHasAllTypes()
    {
        var id = await _service.AddProductAsync(
            "types",
            "Zażółć \"gęślą\"",
            12.5m,
            new
            {
                tags = new[] { "a", "b,c" },
                availableFrom = "2026-01-31",
                details = new { color = "red" },
            }
        );

        var (status, row) = await _service.GetAsync($"/api/shop/products/{id}");

        Assert.Equal(200, status);
        Assert.Equal("Zażółć \"gęślą\"", row.GetProperty("name").GetString());
        Assert.Equal(12.5m, row.GetProperty("price").GetDecimal());
        Assert.Equal(0, row.GetProperty("stock").GetInt32());
        Assert.True(row.GetProperty("isSold").GetBoolean());
        Assert.Equal("2026-01-31", row.GetProperty("availableFrom").GetString());
        Assert.Equal("""["a","b,c"]""", row.GetProperty("tags").GetRawText());
        Assert.Equal("red", row.GetProperty("details").GetProperty("color").GetString());
        Assert.EndsWith("Z", row.GetProperty("changedAt").GetString(), StringComparison.Ordinal);
        Assert.Equal(System.Text.Json.JsonValueKind.Null, row.GetProperty("description").ValueKind);
        Assert.True(row.GetProperty("rowVersion").GetInt64() > 0);
    }

    [Theory]
    [InlineData("code=f1", "f1")]
    [InlineData("codeIn=f1,f3", "f1,f3")]
    [InlineData("q=fILTer&priceFrom=20", "f2,f3")]
    [InlineData("q=filter&priceTo=20", "f1")]
    [InlineData("q=F2", "f2")]
    [InlineData("nameContains=50%25", "f3")]
    [InlineData("q=5_%25", "")]
    [InlineData("q=f%25r", "")]
    [InlineData("q=f_lter", "")]
    [InlineData("q=filter&availableFrom=2026-02-01", "f2")]
    [InlineData("q=filter&availableFromTo=2026-02-01", "f1")]
    [InlineData("q=filter&code=&sort=price&desc=true", "f3,f2,f1")]
    [InlineData("q=filter&sort=price&pageSize=1&page=2", "f2")]
    public async Task Filters(string query, string expected)
    {
        await using var service = await shop.StartAsync();
        if ((await service.CodesAsync("code=f1")).Length == 0)
        {
            await service.AddProductAsync("f1", "Filter one", 10, new { availableFrom = "2026-01-31" });
            await service.AddProductAsync("f2", "Filter two", 20, new { availableFrom = "2026-02-01" });
            await service.AddProductAsync("f3", "Filter 50%", 30);
        }

        Assert.Equal(expected, string.Join(',', await service.CodesAsync(query)));
    }

    [Theory]
    [InlineData("price=1", "price")]
    [InlineData("Unknown=1", "Unknown")]
    [InlineData("rowVersion=1", "rowVersion")]
    [InlineData("stock=many", "stock")]
    [InlineData("stock=99999999999", "stock")]
    [InlineData("stock=1&stock=2", "stock")]
    [InlineData("availableFrom=31.01.2026", "availableFrom")]
    [InlineData("isSold=yes", "isSold")]
    [InlineData("idIn=1", "idIn")]
    [InlineData("code=12345678901", "code")]
    [InlineData("page=0", "page")]
    [InlineData("pageSize=201", "pageSize")]
    [InlineData("sort=tags", "sort")]
    [InlineData("desc=1", "desc")]
    [InlineData("after=nonsense", "after")]
    [InlineData("after=e30", "after")]
    public async Task AWrongParameterIsRefusedByName(string query, string field)
    {
        var (status, problem) = await _service.GetAsync($"/api/shop/products?{query}");

        Assert.Equal(400, status);
        Assert.True(problem.GetProperty("errors").TryGetProperty(field, out _), problem.ToString());
    }

    /// <summary>By each place where empty and repeated values can be, in both directions.</summary>
    [Theory]
    [InlineData("sort=id")]
    [InlineData("sort=id&desc=true")]
    [InlineData("sort=availableFrom")]
    [InlineData("sort=availableFrom&desc=true")]
    [InlineData("sort=price&desc=true")]
    [InlineData("sort=changedAt")]
    public async Task PagesByTheLastRowGiveTheWholeList(string sort)
    {
        await using var service = await shop.StartAsync();
        if ((await service.CodesAsync("code=c0")).Length == 0)
        {
            for (var i = 0; i < 9; i++)
            {
                object more = i % 3 == 0 ? new { } : new { availableFrom = $"2026-01-0{(i % 2) + 1}" };
                await service.AddProductAsync($"c{i}", "Cursor", 1 + Math.Floor(i / 4m), more);
            }
        }
        var whole = await service.CodesAsync($"q=cursor&{sort}");
        Assert.Equal(9, whole.Length);

        List<string> found = [];
        for (string? after = ""; after is not null; )
        {
            var (_, page) = await service.GetAsync($"/api/shop/products?q=cursor&{sort}&pageSize=2&after={after}");
            found.AddRange(
                page.GetProperty("items").EnumerateArray().Select(row => row.GetProperty("code").GetString()!)
            );
            after = page.GetProperty("next").GetString();
            Assert.Equal(after is not null, page.GetProperty("hasMore").GetBoolean());
        }

        Assert.Equal(whole, found);
    }

    [Fact]
    public async Task ACursorOfAnotherOrderIsRefused()
    {
        await _service.AddProductAsync("o1", "Order");
        await _service.AddProductAsync("o2", "Order");
        var (_, page) = await _service.GetAsync("/api/shop/products?q=order&pageSize=1");
        var after = page.GetProperty("next").GetString();

        Assert.Equal(400, (await _service.GetAsync($"/api/shop/products?sort=price&after={after}")).Status);
        Assert.Equal(400, (await _service.GetAsync($"/api/shop/products?desc=true&after={after}")).Status);
        Assert.Equal(400, (await _service.GetAsync($"/api/shop/products?page=2&after={after}")).Status);
    }

    [Fact]
    public async Task AListWithoutAnIdentifierHasOnlyPages()
    {
        var (status, page) = await _service.GetAsync("/api/shop/product-lines?pageSize=1&sort=name");

        Assert.Equal(200, status);
        Assert.False(page.TryGetProperty("next", out _));
        Assert.Equal(404, (await _service.GetAsync($"/api/shop/product-lines/{Guid.NewGuid()}")).Status);
    }

    [Fact]
    public async Task ARowThatIsNotThereIsNotFound()
    {
        Assert.Equal(404, (await _service.GetAsync($"/api/shop/products/{Guid.NewGuid()}")).Status);
        Assert.Equal(400, (await _service.GetAsync("/api/shop/products/1")).Status);
    }
}
