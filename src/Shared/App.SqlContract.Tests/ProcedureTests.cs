using System.Net;

namespace App.SqlContract.Tests;

public sealed class ProcedureTests(Shop shop) : IAsyncLifetime
{
    private const string Create = "/api/shop/product-create";

    private ShopService _service = null!;

    public async ValueTask InitializeAsync() => _service = await shop.StartAsync();

    public ValueTask DisposeAsync() => _service.DisposeAsync();

    [Fact]
    public async Task TheVersionGoesInAndComesOut()
    {
        var id = await _service.AddProductAsync("version");
        var version = await VersionAsync();

        var (status, result) = await ChangeAsync(version);
        Assert.Equal(200, status);
        Assert.Equal(await VersionAsync(), result.GetProperty("rowVersion").GetInt64());

        var (conflict, problem) = await ChangeAsync(version);
        Assert.Equal(409, conflict);
        Assert.Equal("U1901", problem.GetProperty("dbError").GetString());
        Assert.Equal("Somebody has changed it.", problem.GetProperty("errors").GetProperty("priceNow")[0].GetString());

        async Task<long> VersionAsync() =>
            (await _service.GetAsync($"/api/shop/products/{id}")).Body.GetProperty("rowVersion").GetInt64();

        Task<(int Status, System.Text.Json.JsonElement Body)> ChangeAsync(long rowVersion) =>
            _service.PostAsync(
                "/api/shop/product-change-price",
                new
                {
                    id,
                    price = 5,
                    rowVersion,
                }
            );
    }

    [Fact]
    public async Task WhoeverMayOnlyReadChangesNothing()
    {
        await using var reading = await shop.StartAsync(configure: options => options.IsReadOnly = _ => true);

        var (status, problem) = await reading.PostAsync(
            Create,
            new
            {
                code = "readonly",
                name = "Pen",
                price = 1,
            }
        );

        Assert.Equal(403, status);
        Assert.Equal("You can only read here. Nothing was changed.", problem.GetProperty("detail").GetString());
        Assert.Empty(await reading.CodesAsync("code=readonly"));
    }

    [Fact]
    public async Task ObjectsAndListsOfThem()
    {
        await _service.AddProductAsync("line1");
        await _service.AddProductAsync("line2");

        var (status, _) = await _service.PostAsync(
            "/api/shop/lines-add",
            new
            {
                lines = new object[]
                {
                    new
                    {
                        code = "line1",
                        quantity = 1,
                        note = """a "quoted", \ {text}""",
                    },
                    new { code = "line2", quantity = 2 },
                },
                first = new
                {
                    code = "line1",
                    quantity = 3,
                    note = "",
                },
            }
        );

        Assert.Equal(204, status);
        var (_, page) = await _service.GetAsync("/api/shop/product-lines?codeIn=line1,line2&sort=quantity");
        Assert.Equal(
            [1, 2, 3],
            page.GetProperty("items").EnumerateArray().Select(row => row.GetProperty("quantity").GetInt32())
        );
        await shop.RunAsync(
            """
            do $$ begin
                assert (select note = 'a "quoted", \ {text}' from shop.lines where quantity = 1), 'quoted';
                assert (select note is null from shop.lines where quantity = 2), 'missing';
                assert (select note = '' from shop.lines where quantity = 3), 'empty';
            end $$
            """
        );
    }

    [Theory]
    [InlineData("""{"name":"Pen","code":"x","price":1,"extra":1}""", "extra")]
    [InlineData("""{"name":"Pen","code":"x","price":1,"Tags":[]}""", "Tags")]
    [InlineData("""{"name":"Pen","code":"x","price":"1"}""", "price")]
    [InlineData("""{"name":7,"code":"x","price":1}""", "name")]
    [InlineData("""{"name":"Pen","code":"x","price":1,"tags":"a"}""", "tags")]
    [InlineData("""{"name":"Pen","code":"x","price":1,"tags":["a",1]}""", "tags[1]")]
    [InlineData("""{"name":"Pen","code":"x","price":1,"availableFrom":"tomorrow"}""", "availableFrom")]
    [InlineData("""{"code":"x","price":1}""", "name")]
    public async Task AWrongFieldIsRefusedByName(string json, string field)
    {
        var (status, problem) = await _service.PostTextAsync(Create, json);

        Assert.Equal(400, status);
        Assert.True(problem.GetProperty("errors").TryGetProperty(field, out _), problem.ToString());
    }

    [Theory]
    [InlineData("[]")]
    [InlineData("{")]
    [InlineData("null")]
    [InlineData("""{"name":"Pen","name":"Pencil","code":"x","price":1}""")]
    public async Task ABodyThatIsNotOneObjectIsRefused(string json) =>
        Assert.Equal(400, (await _service.PostTextAsync(Create, json)).Status);

    [Fact]
    public async Task AFieldOfAnObjectInAListIsRefusedByName()
    {
        var (status, problem) = await _service.PostTextAsync(
            "/api/shop/lines-add",
            """{"lines":[{"code":"a"},{"quantity":"many"}]}"""
        );

        Assert.Equal(400, status);
        Assert.True(problem.GetProperty("errors").TryGetProperty("lines[1].quantity", out _), problem.ToString());
    }

    /// <summary>What a procedure did not check, and what is not the fault of the request.</summary>
    [Theory]
    [InlineData("U1001", 400, true)]
    [InlineData("U1301", 403, true)]
    [InlineData("U1401", 404, true)]
    [InlineData("U1901", 409, true)]
    [InlineData("23505", 409, false)]
    [InlineData("23P01", 409, false)]
    [InlineData("23503", 409, false)]
    [InlineData("23502", 400, false)]
    [InlineData("23514", 400, false)]
    [InlineData("40P01", 503, false)]
    [InlineData("57014", 503, false)]
    [InlineData("U0001", 500, false)]
    [InlineData("42501", 500, false)]
    public async Task EachErrorHasItsStatusAndOnlyARefusalIsQuoted(string state, int expected, bool isQuoted)
    {
        var (status, problem) = await _service.PostAsync("/api/shop/fail", new { state });

        Assert.Equal(expected, status);
        Assert.Equal(isQuoted, problem.ToString().Contains("secret", StringComparison.Ordinal));
    }

    [Fact]
    public async Task ARefusedChangeLeavesNothing()
    {
        await _service.AddProductAsync("twice");
        Assert.Equal(
            409,
            (
                await _service.PostAsync(
                    Create,
                    new
                    {
                        name = "Pen",
                        code = "twice",
                        price = 1,
                    }
                )
            ).Status
        );
        Assert.Equal(
            400,
            (
                await _service.PostAsync(
                    Create,
                    new
                    {
                        name = "Pen",
                        code = "minus",
                        price = -1,
                    }
                )
            ).Status
        );
        Assert.Empty(await _service.CodesAsync("code=minus"));
    }

    /// <summary>With one connection in all, so a request that would hold it stops everybody.</summary>
    [Fact]
    public async Task ASlowRequestDoesNotHoldAConnection()
    {
        await using var service = await shop.StartAsync(connections: 1);
        var body = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var content = new SlowContent(body.Task);
        var slow = service.Client.PostAsync(Create, content, TestContext.Current.CancellationToken);
        await content.Started;

        Assert.Empty(await service.CodesAsync("code=nobody"));

        body.SetResult();
        using var answer = await slow;
        Assert.Equal(HttpStatusCode.OK, answer.StatusCode);
    }

    private sealed class SlowContent(Task rest) : HttpContent
    {
        private readonly TaskCompletionSource _started = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task Started => _started.Task;

        protected override async Task SerializeToStreamAsync(Stream stream, TransportContext? context)
        {
            await stream.WriteAsync("""{"name":"Slow","""u8.ToArray());
            await stream.FlushAsync();
            _started.SetResult();
            await rest;
            await stream.WriteAsync(""" "code":"slow","price":1}"""u8.ToArray());
        }

        protected override bool TryComputeLength(out long length)
        {
            length = 0;
            return false;
        }
    }
}
