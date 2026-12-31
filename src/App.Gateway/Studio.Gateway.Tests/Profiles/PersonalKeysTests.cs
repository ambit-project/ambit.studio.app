using System.Net;
using System.Text.Json;

namespace Studio.Gateway.Tests.Profiles;

/// <summary>How a person manages keys of agents, and what a wrong key gets. What an agent can do is in the tests of the system.</summary>
public sealed class PersonalKeysTests(TestDatabase database) : IAsyncLifetime
{
    private readonly GatewaySite _site = new(database);

    public ValueTask InitializeAsync() => ValueTask.CompletedTask;

    public ValueTask DisposeAsync() => _site.DisposeAsync();

    [Fact]
    public async Task TheKeyIsShownOnceAndThenOnlyItsBeginning()
    {
        var anna = await _site.AddPersonAsync("sales");
        var browser = await _site.SignInAsync(anna);

        using var created = await CreateAsync(browser, days: 30);
        Assert.Equal(HttpStatusCode.OK, created.StatusCode);
        Assert.Equal("no-store", created.Headers.CacheControl!.ToString());
        var answer = await ReadAsync(created);
        var key = answer.GetProperty("key").GetString()!;
        Assert.Matches("^pat_[A-Za-z0-9_-]{43}$", key);

        using var shown = await browser.SendAsync(HttpMethod.Get, $"/api/profiles/{anna.Id}");
        var profile = await ReadAsync(shown);
        var one = Assert.Single(profile.GetProperty("keys").EnumerateArray());
        Assert.Equal(
            ("Laptop", key[..8], true),
            (
                one.GetProperty("name").GetString(),
                one.GetProperty("beginning").GetString(),
                one.GetProperty("isReadOnly").GetBoolean()
            )
        );
        Assert.DoesNotContain(key[8..], profile.GetRawText(), StringComparison.Ordinal);

        var address = $"/api/profiles/{anna.Id}/keys/{answer.GetProperty("id").GetGuid()}";
        using var revoked = await browser.SendAsync(HttpMethod.Delete, address);
        Assert.Equal(HttpStatusCode.NoContent, revoked.StatusCode);
        using var again = await browser.SendAsync(HttpMethod.Delete, address);
        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);
    }

    [Fact]
    public async Task AWrongValidityIsShownAtItsField()
    {
        var browser = await _site.SignInAsync(await _site.AddPersonAsync("sales"));

        using var answer = await CreateAsync(browser, days: 31);

        Assert.Equal(HttpStatusCode.BadRequest, answer.StatusCode);
        Assert.True((await ReadAsync(answer)).GetProperty("errors").TryGetProperty("days", out _));
    }

    [Fact]
    public async Task AfterManyWrongKeysAlsoAGoodOneWaits()
    {
        var key = await database.AddPersonalKeyAsync(await _site.AddPersonAsync("sales"));
        // There is no service for agents here, so a good key gets as far as the gateway can go.
        Assert.Equal(HttpStatusCode.BadGateway, await AskAsync(key.Text));
        Assert.Equal(HttpStatusCode.Unauthorized, await AskAsync("pat_short"));

        for (var i = 0; i < 20; i++)
        {
            Assert.Equal(HttpStatusCode.Unauthorized, await AskAsync(PersonalKeys.NewText()));
        }

        Assert.Equal(HttpStatusCode.TooManyRequests, await AskAsync(key.Text));
    }

    private static Task<HttpResponseMessage> CreateAsync(Browser browser, int days) =>
        browser.SendAsync(
            HttpMethod.Post,
            "/api/profiles/own/keys",
            new
            {
                Name = "Laptop",
                Days = days,
                ReadOnly = true,
            }
        );

    private async Task<HttpStatusCode> AskAsync(string key)
    {
        using var client = _site.OpenClient();
        client.DefaultRequestHeaders.Add("Authorization", $"Bearer {key}");
        using var answer = await client.PostAsync("/mcp", null, TestContext.Current.CancellationToken);
        return answer.StatusCode;
    }

    private static async Task<JsonElement> ReadAsync(HttpResponseMessage answer) =>
        await answer.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
}
