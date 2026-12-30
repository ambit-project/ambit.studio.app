namespace App.SqlContract.Tests;

public sealed class FunctionTests(Shop shop) : IAsyncLifetime
{
    private ShopService _service = null!;

    public async ValueTask InitializeAsync() =>
        _service = await shop.StartAsync(configure: options => options.MaxFunctionRows = 2);

    public ValueTask DisposeAsync() => _service.DisposeAsync();

    [Fact]
    public async Task ReadsOnBehalfOfThePersonWithDefaults()
    {
        await _service.AddProductAsync("fn1", price: 0.01m);

        var (status, result) = await _service.GetAsync("/api/shop/cheaper-than?price=0.015");

        Assert.Equal(200, status);
        var row = result.GetProperty("items")[0];
        Assert.Equal(("fn1", "anna", "none"), (Text("code"), Text("askedBy"), Text("wasNamed")));

        string? Text(string name) => row.GetProperty(name).GetString();
    }

    [Fact]
    public async Task AnEmptyTextIsAValueAndNotTheDefault()
    {
        await _service.AddProductAsync("fn2", price: 0.02m);

        var (_, result) = await _service.GetAsync("/api/shop/cheaper-than?price=0.03&name=");

        Assert.Equal("", result.GetProperty("items")[0].GetProperty("wasNamed").GetString());
    }

    [Fact]
    public async Task SaysWhenThereIsMoreThanItReturns()
    {
        for (var i = 3; i < 6; i++)
        {
            await _service.AddProductAsync($"fn{i}");
        }

        var (_, result) = await _service.GetAsync("/api/shop/cheaper-than?price=1000");

        Assert.Equal(2, result.GetProperty("items").GetArrayLength());
        Assert.True(result.GetProperty("hasMore").GetBoolean());
    }

    [Theory]
    [InlineData("", "price")]
    [InlineData("?price=", "price")]
    [InlineData("?price=cheap", "price")]
    [InlineData("?price=1&limit=1", "limit")]
    public async Task AWrongParameterIsRefusedByName(string query, string field)
    {
        var (status, problem) = await _service.GetAsync($"/api/shop/cheaper-than{query}");

        Assert.Equal(400, status);
        Assert.True(problem.GetProperty("errors").TryGetProperty(field, out _), problem.ToString());
    }
}
