using System.Net;
using System.Text.Json;

namespace App.SqlContract.Tests;

public sealed class ContractTests(Shop shop)
{
    [Fact]
    public async Task AStrangerLearnsNothing()
    {
        await using var service = await shop.StartAsync();
        service.Client.DefaultRequestHeaders.Clear();

        Assert.Equal(401, (await service.GetAsync("/api/shop/products")).Status);
        Assert.Equal(401, (await service.GetAsync("/api/shop/unknown")).Status);
        Assert.Equal(401, (await service.PostAsync("/api/shop/product-create", new { })).Status);
    }

    [Fact]
    public async Task AnUnknownAddressOrMethodIsNotFound()
    {
        await using var service = await shop.StartAsync();

        Assert.Equal(404, (await service.GetAsync("/api/shop/unknown")).Status);
        Assert.Equal(404, (await service.GetAsync("/api/shop/product-create")).Status);
        Assert.Equal(404, (await service.PostAsync("/api/shop/products", new { })).Status);
    }

    [Fact]
    public async Task AReloadAddsAndRemovesAddresses()
    {
        await shop.RunAsync("create schema live_app; grant usage on schema live_app to shop");
        await using var service = await shop.StartAsync("live");
        Assert.Equal(404, (await service.GetAsync("/api/live/now")).Status);

        await shop.RunAsync(
            """
            create view live_app.now as select 1 as one;
            alter view live_app.now owner to shop_owner;
            grant select on live_app.now to shop
            """
        );
        Assert.Equal(200, (await service.PostAsync("/reload", null)).Status);
        Assert.Equal(200, (await service.GetAsync("/api/live/now")).Status);

        // A wrong contract does not replace a good one.
        await shop.RunAsync("create view live_app.wrong as select 1.5::float8 as x");
        var (status, problem) = await service.PostAsync("/reload", null);
        Assert.Equal(500, status);
        Assert.Contains("float8", problem.GetProperty("detail").GetString(), StringComparison.Ordinal);
        Assert.Equal(200, (await service.GetAsync("/api/live/now")).Status);

        await shop.RunAsync("drop view live_app.wrong, live_app.now");
        await service.PostAsync("/reload", null);
        Assert.Equal(404, (await service.GetAsync("/api/live/now")).Status);
    }

    [Fact]
    public async Task AWrongContractStopsTheStartAndSaysEverything()
    {
        await shop.RunAsync(
            """
            create schema wrong_app authorization shop_owner;
            grant usage on schema wrong_app to shop;
            create view wrong_app.of_superuser as select 1 as one;
            set role shop_owner;
            create view wrong_app.closed as select 1 as one;
            create view wrong_app.clash as select current_date as valid, current_date as valid_to;
            create view wrong_app.searched as select 1 as one;
            create view wrong_app.silent as select 1 as one;
            comment on view wrong_app.silent is '@tool';
            comment on column wrong_app.searched.one is '@search';
            create function wrong_app.one(p_x int) returns int language sql stable as 'select 1';
            create function wrong_app.writes() returns table (x int) language sql volatile as 'select 1';
            create procedure wrong_app.unnamed(x int) language sql as '';
            create procedure wrong_app.twice(p_x int) language sql as '';
            create procedure wrong_app.twice(p_x text) language sql as '';
            create procedure wrong_app.typed(p_x timestamp) language sql as '';
            reset role
            """
        );

        var error = await Assert.ThrowsAsync<InvalidContractException>(() => shop.StartAsync("wrong"));

        foreach (
            var problem in (string[])
                [
                    "wrong_app.of_superuser: it belongs to postgres",
                    "wrong_app.closed: this service has no right",
                    "wrong_app.clash: two filters would have the name validTo",
                    "wrong_app.searched: one is not a text",
                    "wrong_app.silent: a tool needs a sentence",
                    "wrong_app.one: a function has to return a table",
                    "wrong_app.writes: a function only reads",
                    "wrong_app.unnamed: the parameter 'x' has to start with p_",
                    "wrong_app.twice: there are more objects",
                    "wrong_app.typed: p_x has the type timestamp",
                ]
        )
        {
            Assert.Contains(problem, error.Message, StringComparison.Ordinal);
        }
        Assert.Contains(
            "no such schema",
            (await Assert.ThrowsAsync<InvalidContractException>(() => shop.StartAsync("missing"))).Message,
            StringComparison.Ordinal
        );
    }

    [Fact]
    public async Task WithoutTheDatabaseItStartsAndTriesAgain()
    {
        await shop.RunAsync("create role late login in role shop");
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        await using var service = await shop.StartAsync(role: "late");
        Assert.Equal(503, (await service.GetAsync("/api/shop/products")).Status);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, await HealthAsync());

        await shop.RunAsync("alter role late password 'test'");
        while (await HealthAsync() != HttpStatusCode.OK)
        {
            await Task.Delay(100, limit.Token);
        }
        Assert.Equal(200, (await service.GetAsync("/api/shop/products")).Status);

        async Task<HttpStatusCode> HealthAsync()
        {
            using var answer = await service.Client.GetAsync("/health", limit.Token);
            return answer.StatusCode;
        }
    }

    [Fact]
    public async Task TheDescriptionKnowsWhatCanBeEmptyAndWhatIsRequired()
    {
        await using var service = await shop.StartAsync();
        var (_, document) = await service.GetAsync("/openapi.json");
        var schemas = document.GetProperty("components").GetProperty("schemas");

        Assert.Equal("""{"type":"string","maxLength":200}""", Property("ShopProductsRow", "name"));
        Assert.Equal("""{"type":"string","maxLength":10}""", Property("ShopProductsRow", "code"));
        Assert.Equal("""{"type":["string","null"],"format":"date"}""", Property("ShopProductsRow", "availableFrom"));
        Assert.Equal("""{"type":["string","null"]}""", Property("ShopProductsRow", "loudName"));
        Assert.Equal("""{"type":"array","items":{"type":"string"}}""", Property("ShopProductsRow", "tags"));
        // An outer join can empty it, although the table does not allow it.
        Assert.Equal("""{"type":["integer","null"],"format":"int32"}""", Property("ShopProductLinesRow", "quantity"));
        Assert.Equal(
            """["name","code","price"]""",
            Compact(schemas.GetProperty("ShopProductCreateRequest").GetProperty("required"))
        );
        var paths = document.GetProperty("paths").EnumerateObject().Select(path => path.Name);
        Assert.Equal(
            [
                "/api/shop/cheaper-than",
                "/api/shop/fail",
                "/api/shop/lines-add",
                "/api/shop/product-change-price",
                "/api/shop/product-create",
                "/api/shop/product-lines",
                "/api/shop/products",
                "/api/shop/products/{id}",
            ],
            paths
        );

        string Property(string schema, string name) =>
            Compact(schemas.GetProperty(schema).GetProperty("properties").GetProperty(name));
    }

    [Fact]
    public async Task ACommentDescribesTheOperationAndMayMakeItATool()
    {
        await using var service = await shop.StartAsync();
        var (_, document) = await service.GetAsync("/openapi.json");

        Assert.Equal(("Everything that the shop sells. Find one by its code.", true), Read("products", "get"));
        // The list finds one row too, so its own address is not another tool.
        Assert.Equal(("Everything that the shop sells. Find one by its code.", false), Read("products/{id}", "get"));
        Assert.Equal(
            ("Changes the price. Send the rowVersion that you have read.", true),
            Read("product-change-price", "post")
        );
        Assert.Equal(("Only for people.", false), Read("cheaper-than", "get"));
        Assert.Equal((null, false), Read("product-create", "post"));

        (string? Description, bool IsTool) Read(string address, string method)
        {
            var operation = document.GetProperty("paths").GetProperty($"/api/shop/{address}").GetProperty(method);
            return (
                operation.TryGetProperty("description", out var description) ? description.GetString() : null,
                operation.TryGetProperty("x-tool", out var isTool) && isTool.GetBoolean()
            );
        }
    }

    private static string Compact(JsonElement json) => JsonSerializer.Serialize(json);
}
