using System.Net;

namespace Studio.Gateway.Tests.Http;

public sealed class ApiPageTests(TestDatabase database)
{
    [Fact]
    public async Task OnlyTheScriptOfThePageMayRunInIt()
    {
        await using var gateway = Service.Start<Program>(database);
        using var client = gateway.CreateClient();

        using var answer = await client.GetAsync("/scalar/", TestContext.Current.CancellationToken);
        var page = await answer.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        var policy = Assert.Single(answer.Headers.GetValues("Content-Security-Policy"));

        Assert.True(answer.IsSuccessStatusCode);
        var nonce = policy.Split("'nonce-")[1].Split('\'')[0];
        Assert.Contains($"nonce=\"{nonce}\"", page);
        Assert.All(["crm", "delivery", "billing", "gateway"], name => Assert.Contains($"openapi/{name}.json", page));
        Assert.DoesNotContain("https://", page);
    }

    [Theory]
    [InlineData("/scalar/")]
    [InlineData("/openapi/gateway.json")]
    [InlineData("/openapi/crm.json")]
    public async Task ItCanBeTurnedOff(string address)
    {
        await using var gateway = Service.Start<Program>(database, settings: [("API_DOCS", "false")]);
        using var client = gateway.CreateClient();
        using var answer = await client.GetAsync(address, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.NotFound, answer.StatusCode);
    }
}
