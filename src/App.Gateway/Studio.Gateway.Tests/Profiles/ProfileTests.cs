using System.Net;
using System.Text.Json;

namespace Studio.Gateway.Tests.Profiles;

public sealed class ProfileTests(TestDatabase database) : IAsyncLifetime
{
    private readonly GatewaySite _site = new(database);

    public ValueTask InitializeAsync() => ValueTask.CompletedTask;

    public ValueTask DisposeAsync() => _site.DisposeAsync();

    [Fact]
    public async Task TheProfileSaysWhereAndHowThePersonSignedIn()
    {
        var anna = await _site.AddPersonAsync("sales");
        await SignInFromAsync(anna, "wrong password", "Phone");
        var browser = await SignInFromAsync(anna, SamplePassword.Value, "Computer");

        var profile = await ProfileAsync(browser, anna);

        Assert.Equal(anna.Login, profile.GetProperty("login").GetString());
        Assert.Equal("""["sales"]""", profile.GetProperty("roles").GetRawText());
        Assert.Contains("crm.view", profile.GetProperty("permissions").GetRawText(), StringComparison.Ordinal);
        Assert.Equal(["Computer ok", "Phone failed"], SignInsOf(profile));
        // The other session was made by the test, without a browser.
        Assert.Equal(["Computer this", " "], SessionsOf(profile));
        // The hash of a session would be a key for the services.
        Assert.DoesNotContain("hash", profile.GetRawText(), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task OnlyTheOwnProfileIsOpenAndAnAdministratorSeesAll()
    {
        var anna = await _site.AddPersonAsync("sales");
        var manager = await _site.SignInAsync(await _site.AddPersonAsync("sales_manager"));
        var administrator = await _site.SignInAsync(await _site.AddPersonAsync("admin"));

        Assert.Equal(HttpStatusCode.Forbidden, await manager.StatusOfAsync($"/api/profiles/{anna.Id}"));
        // Not even whether there is such a person.
        Assert.Equal(HttpStatusCode.Forbidden, await manager.StatusOfAsync($"/api/profiles/{Guid.NewGuid()}"));
        Assert.Equal(HttpStatusCode.OK, await administrator.StatusOfAsync($"/api/profiles/{anna.Id}"));
        Assert.Equal(HttpStatusCode.NotFound, await administrator.StatusOfAsync($"/api/profiles/{Guid.NewGuid()}"));
        Assert.Equal(HttpStatusCode.Forbidden, await EndAsync(manager, $"{anna.Id}/sessions"));
        Assert.Equal(HttpStatusCode.Unauthorized, await _site.OpenBrowser().StatusOfAsync($"/api/profiles/{anna.Id}"));
    }

    [Fact]
    public async Task WithATemporaryPasswordThereIsNoProfile()
    {
        var anna = await database.AddPersonAsync(["admin"], SamplePassword.Hash, mustChangePassword: true);
        var browser = await _site.SignInAsync(anna);

        Assert.Equal(HttpStatusCode.Forbidden, await browser.StatusOfAsync($"/api/profiles/{anna.Id}"));
        Assert.Equal(HttpStatusCode.OK, await browser.StatusOfAsync("/api/auth/me"));
    }

    [Fact]
    public async Task ASessionIsEndedAloneOrTogetherWithTheOthers()
    {
        var anna = await _site.AddPersonAsync("sales");
        var stranger = await _site.SignInAsync(await _site.AddPersonAsync("sales"));
        var here = await SignInFromAsync(anna, SamplePassword.Value, "Here");
        var phone = await SignInFromAsync(anna, SamplePassword.Value, "Phone");
        var tablet = await SignInFromAsync(anna, SamplePassword.Value, "Tablet");
        var id = (await ProfileAsync(here, anna))
            .GetProperty("sessions")
            .EnumerateArray()
            .Single(session => session.GetProperty("browser").GetString() == "Phone")
            .GetProperty("id")
            .GetString();

        Assert.Equal(HttpStatusCode.NoContent, await EndAsync(here, $"{anna.Id}/sessions/{id}"));
        Assert.Equal(HttpStatusCode.NoContent, await EndAsync(here, $"{anna.Id}/sessions/{id}"));
        Assert.Equal(HttpStatusCode.Unauthorized, await phone.StatusOfAsync("/api/auth/me"));
        Assert.Equal(HttpStatusCode.OK, await tablet.StatusOfAsync("/api/auth/me"));

        Assert.Equal(HttpStatusCode.NoContent, await EndAsync(here, $"{anna.Id}/sessions"));
        Assert.Equal(HttpStatusCode.Unauthorized, await tablet.StatusOfAsync("/api/auth/me"));
        Assert.Equal(["Here this"], SessionsOf(await ProfileAsync(here, anna)));
        Assert.Equal(HttpStatusCode.OK, await stranger.StatusOfAsync("/api/auth/me"));
    }

    /// <summary>The address in the path says whose session it is, so an id alone ends nothing.</summary>
    [Fact]
    public async Task ASessionOfSomebodyElseIsNotTouched()
    {
        var anna = await _site.AddPersonAsync("sales");
        var piotr = await _site.AddPersonAsync("sales");
        var annas = await _site.SignInAsync(anna);
        var piotrs = await _site.SignInAsync(piotr);
        var id = (await ProfileAsync(annas, anna)).GetProperty("sessions")[0].GetProperty("id").GetString();

        Assert.Equal(HttpStatusCode.NoContent, await EndAsync(piotrs, $"{piotr.Id}/sessions/{id}"));

        Assert.Equal(HttpStatusCode.OK, await annas.StatusOfAsync("/api/auth/me"));
    }

    private async Task<Browser> SignInFromAsync(Person person, string password, string name)
    {
        var browser = _site.OpenBrowser();
        using var answer = await browser.SendAsync(
            HttpMethod.Post,
            "/api/auth/sign-in",
            new { person.Login, password },
            ("User-Agent", name)
        );
        return browser;
    }

    private static async Task<HttpStatusCode> EndAsync(Browser browser, string path)
    {
        using var answer = await browser.SendAsync(HttpMethod.Delete, $"/api/profiles/{path}");
        return answer.StatusCode;
    }

    private static async Task<JsonElement> ProfileAsync(Browser browser, Person person)
    {
        using var answer = await browser.SendAsync(HttpMethod.Get, $"/api/profiles/{person.Id}");
        Assert.Equal(HttpStatusCode.OK, answer.StatusCode);
        return await answer.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
    }

    private static List<string> SignInsOf(JsonElement profile) =>
        [
            .. profile
                .GetProperty("signIns")
                .EnumerateArray()
                .Select(one =>
                    $"{one.GetProperty("browser")} {(one.GetProperty("succeeded").GetBoolean() ? "ok" : "failed")}"
                ),
        ];

    private static List<string> SessionsOf(JsonElement profile) =>
        [
            .. profile
                .GetProperty("sessions")
                .EnumerateArray()
                .Select(one =>
                    $"{one.GetProperty("browser")} {(one.GetProperty("isCurrent").GetBoolean() ? "this" : "")}"
                ),
        ];
}
