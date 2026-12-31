using System.Net;
using System.Text.Json;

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
        Assert.All(["crm", "presales", "delivery", "billing", "marketing", "jobs", "gateway"], name =>
            Assert.Contains($"openapi/{name}.json", page)
        );
        Assert.DoesNotContain("https://", page);
    }

    [Theory]
    [InlineData("/scalar/")]
    [InlineData("/openapi/gateway.json")]
    [InlineData("/openapi/crm.json")]
    [InlineData("/openapi/marketing.json")]
    public async Task ItCanBeTurnedOff(string address)
    {
        await using var gateway = Service.Start<Program>(database, settings: [("API_DOCS", "false")]);
        using var client = gateway.CreateClient();
        using var answer = await client.GetAsync(address, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.NotFound, answer.StatusCode);
    }

    [Theory]
    [InlineData("true", true)]
    [InlineData("false", false)]
    public async Task TheMenuKnowsWhetherItIsThere(string setting, bool expected)
    {
        await using var site = new GatewaySite(database, ("API_DOCS", setting));
        var browser = await site.SignInAsync(await site.AddPersonAsync("sales"));
        using var answer = await browser.SendAsync(HttpMethod.Get, "/api/auth/me");
        var me = await answer.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        Assert.Equal(expected, me.GetProperty("hasApiPage").GetBoolean());
    }
}
