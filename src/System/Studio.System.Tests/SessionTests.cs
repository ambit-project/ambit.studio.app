using System.Net;
using System.Security.Cryptography;
using System.Text;
using Studio.Shared.Sessions;

namespace Studio.SystemTests;

public sealed class SessionTests(TestDatabase database) : IAsyncLifetime
{
    // Nothing is there yet, so a person who may enter gets 404, others 403, and strangers 401.
    private const string Crm = "/api/crm/anything";
    private const string Delivery = "/api/delivery/anything";

    private readonly StudioSystem _system = new(database);

    public ValueTask InitializeAsync() => ValueTask.CompletedTask;

    public ValueTask DisposeAsync() => _system.DisposeAsync();

    [Fact]
    public async Task SigningOutWorksInBothServicesAtOnce()
    {
        var browser = await _system.SignInAsync(await _system.AddPersonAsync("sales_manager"));
        var kept = browser.WithToken(browser.Token);
        Assert.Equal(HttpStatusCode.NotFound, await kept.StatusOfAsync(Crm));
        Assert.Equal(HttpStatusCode.NotFound, await kept.StatusOfAsync(Delivery));

        using var answer = await browser.SendAsync(HttpMethod.Post, "/api/auth/sign-out");

        Assert.Equal(HttpStatusCode.NoContent, answer.StatusCode);
        Assert.Null(browser.Token);
        foreach (var path in (string[])[Crm, Delivery, "/api/auth/me", "/api/accounts"])
        {
            Assert.Equal(HttpStatusCode.Unauthorized, await kept.StatusOfAsync(path));
        }
    }

    [Theory]
    [InlineData("sales", HttpStatusCode.NotFound, HttpStatusCode.Forbidden)]
    [InlineData("delivery", HttpStatusCode.Forbidden, HttpStatusCode.NotFound)]
    [InlineData("admin", HttpStatusCode.Forbidden, HttpStatusCode.Forbidden)]
    public async Task ARoleOpensOnlyItsServices(string role, HttpStatusCode crm, HttpStatusCode delivery)
    {
        var browser = await _system.SignInAsync(await _system.AddPersonAsync(role));

        Assert.Equal(crm, await browser.StatusOfAsync(Crm));
        Assert.Equal(delivery, await browser.StatusOfAsync(Delivery));
    }

    [Fact]
    public async Task AServiceAsksAboutTheSessionByItself()
    {
        var person = await _system.AddPersonAsync("sales");
        await using var service = Programs.Start(Programs.Crm, database);
        using var client = service.CreateClient();
        var hash = Convert.ToHexStringLower(person.TokenHash);

        Assert.Equal(HttpStatusCode.NotFound, await AskAsync(hash));
        Assert.Equal(HttpStatusCode.Unauthorized, await AskAsync(null));
        Assert.Equal(HttpStatusCode.Unauthorized, await AskAsync(""));
        Assert.Equal(HttpStatusCode.Unauthorized, await AskAsync(hash[..62]));
        Assert.Equal(HttpStatusCode.Unauthorized, await AskAsync(new string('x', 64)));
        Assert.Equal(HttpStatusCode.Unauthorized, await AskAsync(new string('0', 64)));

        async Task<HttpStatusCode> AskAsync(string? value)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, Crm);
            request.Headers.TryAddWithoutValidation(SessionHeader.Name, value);
            using var answer = await client.SendAsync(request, TestContext.Current.CancellationToken);
            return answer.StatusCode;
        }
    }

    [Fact]
    public async Task AHashFromOutsideIsThrownAway()
    {
        var victim = await _system.AddPersonAsync("sales");
        var stolen = Convert.ToHexStringLower(victim.TokenHash);

        using var stranger = await _system
            .OpenBrowser()
            .SendAsync(HttpMethod.Get, Crm, headers: (SessionHeader.Name, stolen));
        Assert.Equal(HttpStatusCode.Unauthorized, stranger.StatusCode);

        var browser = await _system.SignInAsync(await _system.AddPersonAsync("sales"));
        using var answer = await browser.SendAsync(
            HttpMethod.Get,
            Crm,
            headers: (SessionHeader.Name.ToLowerInvariant(), stolen)
        );
        Assert.Equal(HttpStatusCode.NotFound, answer.StatusCode);

        var sent = Assert.Single(_system.Forwarded);
        Assert.Equal([HashOf(browser.Token!)], sent.Headers.GetValues(SessionHeader.Name));
        Assert.False(sent.Headers.Contains("Cookie"));
    }

    [Fact]
    public async Task NeitherTheTokenNorItsHashNorThePasswordGetsToALog()
    {
        var browser = await _system.SignInAsync(await _system.AddPersonAsync("sales_manager"));
        await browser.StatusOfAsync(Crm);
        await browser.StatusOfAsync(Delivery);
        await browser.StatusOfAsync("/api/auth/me");

        var log = string.Join('\n', _system.Log);
        Assert.Contains("/api/crm/anything", log, StringComparison.Ordinal);
        Assert.DoesNotContain(browser.Token!, log, StringComparison.Ordinal);
        Assert.DoesNotContain(HashOf(browser.Token!), log, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(SamplePassword.Value, log, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("cross-site", null, HttpStatusCode.Forbidden)]
    [InlineData("same-site", null, HttpStatusCode.Forbidden)]
    [InlineData("none", null, HttpStatusCode.Forbidden)]
    [InlineData("cross-site", "http://localhost:7510", HttpStatusCode.Forbidden)]
    [InlineData(null, null, HttpStatusCode.Forbidden)]
    [InlineData(null, "https://evil.example", HttpStatusCode.Forbidden)]
    [InlineData(null, "http://localhost:7510", HttpStatusCode.NotFound)]
    [InlineData("same-origin", null, HttpStatusCode.NotFound)]
    public async Task AChangeComesOnlyFromOurPages(string? site, string? origin, HttpStatusCode expected)
    {
        var browser = await _system.SignInAsync(await _system.AddPersonAsync("sales"));

        using var answer = await browser.SendAsync(
            HttpMethod.Post,
            Crm,
            headers: [("Sec-Fetch-Site", site), ("Origin", origin)]
        );

        Assert.Equal(expected, answer.StatusCode);
        Assert.Equal(expected == HttpStatusCode.Forbidden ? 0 : 1, _system.Forwarded.Count);
    }

    [Theory]
    [InlineData("GET", "/api/auth/me")]
    [InlineData("POST", "/api/auth/sign-out")]
    [InlineData("PUT", "/api/auth/password")]
    [InlineData("GET", "/api/accounts")]
    [InlineData("POST", "/api/accounts")]
    [InlineData("PUT", "/api/accounts/00000000-0000-0000-0000-000000000000")]
    [InlineData("POST", "/api/accounts/00000000-0000-0000-0000-000000000000/block")]
    [InlineData("POST", "/api/accounts/00000000-0000-0000-0000-000000000000/unblock")]
    [InlineData("POST", "/api/accounts/00000000-0000-0000-0000-000000000000/temporary-password")]
    [InlineData("GET", "/api/api-keys")]
    [InlineData("POST", "/api/api-keys")]
    [InlineData("POST", "/api/api-keys/00000000-0000-0000-0000-000000000000/revoke")]
    [InlineData("POST", "/api/admin/contract-reload")]
    [InlineData("GET", "/api/unknown")]
    [InlineData("GET", Crm)]
    [InlineData("DELETE", Delivery)]
    public async Task AStrangerGetsNowhere(string method, string path)
    {
        using var answer = await _system.OpenBrowser().SendAsync(new HttpMethod(method), path, new { });

        Assert.Equal(HttpStatusCode.Unauthorized, answer.StatusCode);
        Assert.Empty(_system.Forwarded);
    }

    [Fact]
    public async Task TheCookieIsClosedToScriptsAndOtherSites()
    {
        var person = await _system.AddPersonAsync("sales");

        using var answer = await _system
            .OpenBrowser()
            .SendAsync(HttpMethod.Post, "/api/auth/sign-in", new { person.Login, Password = SamplePassword.Value });

        var cookie = Assert.Single(answer.Headers.GetValues("Set-Cookie"));
        Assert.Equal(["path=/", "secure", "samesite=lax", "httponly"], cookie.Split("; ")[1..]);
        Assert.Equal("no-store", answer.Headers.CacheControl!.ToString());
    }

    private static string HashOf(string token) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
