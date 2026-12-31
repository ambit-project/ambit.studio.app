using System.Net;
using System.Text.Json;

namespace Studio.Gateway.Tests.ApiKeys;

/// <summary>How an administrator manages keys, and what a wrong key gets.</summary>
[Collection(KeysOneByOne.Name)]
public sealed class ApiKeysTests(TestDatabase database) : IAsyncLifetime
{
    private const string Keys = "/api/api-keys";
    private const string Reload = "/api/admin/contract-reload";

    private readonly GatewaySite _site = new(database);

    public async ValueTask InitializeAsync() => await database.ForgetKeysAsync();

    public ValueTask DisposeAsync() => _site.DisposeAsync();

    [Fact]
    public async Task TheKeyIsShownOnceAndThenOnlyItsBeginning()
    {
        var browser = await _site.SignInAsync(await _site.AddPersonAsync("admin"));

        using var created = await browser.SendAsync(HttpMethod.Post, Keys, new { Name = "Pipeline", Days = 90 });
        Assert.Equal(HttpStatusCode.OK, created.StatusCode);
        Assert.Equal("no-store", created.Headers.CacheControl!.ToString());
        var answer = await ReadAsync(created);
        var key = answer.GetProperty("key").GetString()!;
        Assert.Matches("^sk_[A-Za-z0-9_-]{43}$", key);

        using var listed = await browser.SendAsync(HttpMethod.Get, Keys);
        var text = await listed.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        var one = Assert.Single(JsonElement.Parse(text).EnumerateArray());
        Assert.Equal(
            ("Pipeline", key[..7], "active"),
            (
                one.GetProperty("name").GetString(),
                one.GetProperty("beginning").GetString(),
                one.GetProperty("state").GetString()
            )
        );
        Assert.DoesNotContain(key[7..], text, StringComparison.Ordinal);

        var revoke = $"{Keys}/{answer.GetProperty("id").GetGuid()}/revoke";
        using var revoked = await browser.SendAsync(HttpMethod.Post, revoke);
        Assert.Equal(HttpStatusCode.NoContent, revoked.StatusCode);
        using var again = await browser.SendAsync(HttpMethod.Post, revoke);
        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);
    }

    [Fact]
    public async Task AWrongValidityIsShownAtItsField()
    {
        var browser = await _site.SignInAsync(await _site.AddPersonAsync("admin"));

        using var answer = await browser.SendAsync(HttpMethod.Post, Keys, new { Name = "Pipeline", Days = 31 });

        Assert.Equal(HttpStatusCode.BadRequest, answer.StatusCode);
        Assert.True((await ReadAsync(answer)).GetProperty("errors").TryGetProperty("days", out _));
    }

    [Fact]
    public async Task WithoutThePermissionNothingOpens()
    {
        var key = await database.AddKeyAsync(await database.AddPersonAsync(["admin"]));
        var browser = await _site.SignInAsync(await _site.AddPersonAsync("sales_manager"));

        Assert.Equal(HttpStatusCode.Forbidden, await browser.StatusOfAsync(Keys));
        using var created = await browser.SendAsync(HttpMethod.Post, Keys, new { Name = "A", Days = 30 });
        Assert.Equal(HttpStatusCode.Forbidden, created.StatusCode);
        using var revoked = await browser.SendAsync(HttpMethod.Post, $"{Keys}/{key.Id}/revoke");
        Assert.Equal(HttpStatusCode.Forbidden, revoked.StatusCode);
    }

    [Fact]
    public async Task AllWrongKeysGetTheSameAnswer()
    {
        var adam = await _site.AddPersonAsync("admin");
        var expired = await database.AddKeyAsync(adam, days: -1);
        var good = await database.AddKeyAsync(adam);
        var administrator = await _site.SignInAsync(adam);
        var stranger = _site.OpenBrowser();

        var answers = new List<string>
        {
            // The cookie of an administrator alone does not open it.
            await AskAsync(administrator, Reload),
            await AskAsync(stranger, Reload),
            await AskAsync(stranger, $"{Reload}?key={good.Text}"),
            await AskAsync(stranger, Reload, ""),
            await AskAsync(stranger, Reload, good.Text[3..]),
            await AskAsync(stranger, Reload, good.Text[..^1]),
            await AskAsync(stranger, Reload, $"Bearer {good.Text}"),
            await AskAsync(stranger, Reload, TestKey.NewText()),
            await AskAsync(stranger, Reload, expired.Text),
            await AskTwiceAsync(good.Text),
        };

        Assert.StartsWith("401 ", Assert.Single(answers.Distinct()), StringComparison.Ordinal);
    }

    [Fact]
    public async Task AfterManyWrongKeysTheAddressHasToWait()
    {
        var good = await database.AddKeyAsync(await _site.AddPersonAsync("admin"));
        var browser = _site.OpenBrowser();
        // What could not be a key is no guess, so it takes nothing away from a pipeline behind the same address.
        for (var i = 0; i < 25; i++)
        {
            Assert.StartsWith(
                "401 ",
                await AskAsync(browser, Reload, i % 2 == 0 ? null : "x"),
                StringComparison.Ordinal
            );
        }
        for (var i = 0; i < 20; i++)
        {
            Assert.StartsWith("401 ", await AskAsync(browser, Reload, TestKey.NewText()), StringComparison.Ordinal);
        }

        Assert.StartsWith("429 ", await AskAsync(browser, Reload, good.Text), StringComparison.Ordinal);
        // Signing in has a counter of its own.
        await _site.SignInAsync(await _site.AddPersonAsync("sales"));
    }

    /// <summary>With two headers, of which each alone would do.</summary>
    private async Task<string> AskTwiceAsync(string key)
    {
        using var client = _site.OpenClient();
        using var request = new HttpRequestMessage(HttpMethod.Post, Reload);
        request.Headers.Add("X-Admin", [key, key]);
        using var answer = await client.SendAsync(request, TestContext.Current.CancellationToken);
        return await DescribeAsync(answer);
    }

    private static async Task<string> AskAsync(Browser browser, string path, string? key = null)
    {
        using var answer = await browser.SendAsync(HttpMethod.Post, path, headers: ("X-Admin", key));
        return await DescribeAsync(answer);
    }

    private static async Task<string> DescribeAsync(HttpResponseMessage answer)
    {
        var body = await ReadAsync(answer);
        return $"{(int)answer.StatusCode} {body.GetProperty("title")} {body.GetProperty("detail")}";
    }

    private static async Task<JsonElement> ReadAsync(HttpResponseMessage answer) =>
        JsonElement.Parse(await answer.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
}
