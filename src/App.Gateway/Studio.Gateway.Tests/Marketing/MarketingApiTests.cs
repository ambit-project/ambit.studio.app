using System.Globalization;
using System.Net;
using System.Text.Json;
using Studio.Shared.Sessions;

namespace Studio.Gateway.Tests.Marketing;

/// <summary>The gateway answers here by itself, so its own rules have to hold as well.</summary>
public sealed class MarketingApiTests(TestDatabase database) : IAsyncLifetime
{
    private const string List = "/api/marketing/requests";
    private readonly GatewaySite _site = new(database);

    public ValueTask InitializeAsync() => ValueTask.CompletedTask;

    public ValueTask DisposeAsync() => _site.DisposeAsync();

    [Theory]
    [InlineData("sales", HttpStatusCode.OK)]
    [InlineData("sales_manager", HttpStatusCode.OK)]
    [InlineData("marketing", HttpStatusCode.OK)]
    [InlineData("delivery", HttpStatusCode.Forbidden)]
    [InlineData("accountant", HttpStatusCode.Forbidden)]
    [InlineData("admin", HttpStatusCode.Forbidden)]
    public async Task TheModuleIsForSalesAndMarketing(string role, HttpStatusCode expected)
    {
        var browser = await _site.SignInAsync(await _site.AddPersonAsync(role));
        Assert.Equal(expected, await browser.StatusOfAsync(List));
    }

    /// <summary>A service would believe the header, and the gateway may not.</summary>
    [Fact]
    public async Task OnlyTheCookieSaysWhoItIs()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, await _site.OpenBrowser().StatusOfAsync(List));

        var person = await database.AddPersonAsync(["sales"]);
        using var answer = await _site
            .OpenBrowser()
            .SendAsync(HttpMethod.Get, List, headers: (SessionHeader.Name, SessionHeader.Format(person.TokenHash)));
        Assert.Equal(HttpStatusCode.Unauthorized, answer.StatusCode);
    }

    [Fact]
    public async Task AChangeFromAnotherPageIsRefused()
    {
        var anna = await _site.SignInAsync(await _site.AddPersonAsync("sales"));
        using var answer = await anna.SendAsync(
            HttpMethod.Post,
            "/api/marketing/request-create",
            new { },
            ("Sec-Fetch-Site", "cross-site")
        );
        Assert.Equal(HttpStatusCode.Forbidden, answer.StatusCode);
        Assert.Contains("another page", await answer.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task NobodyLoadsTheContractFromOutside()
    {
        var admin = await _site.SignInAsync(await _site.AddPersonAsync("admin"));
        foreach (var browser in (Browser[])[_site.OpenBrowser(), admin])
        {
            using var answer = await browser.SendAsync(HttpMethod.Post, "/internal/sql-contract/reload");
            Assert.True(
                answer.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.MethodNotAllowed,
                $"{answer.StatusCode}"
            );
        }
    }

    [Fact]
    public async Task ARequestGoesTheWholeWay()
    {
        var anna = await _site.SignInAsync(await _site.AddPersonAsync("sales"));
        var iga = await _site.SignInAsync(await _site.AddPersonAsync("marketing"));
        var created = await PostAsync(
            anna,
            "request-create",
            new
            {
                kind = "social_post",
                channel = "facebook",
                title = "Acme",
                dueOn = DateTime.UtcNow.AddDays(7).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            }
        );
        var id = created.GetProperty("id").GetGuid();

        var version = await VersionAsync(iga, id);
        version = Next(await PostAsync(iga, "request-take", new { id, rowVersion = version }));
        version = Next(
            await PostAsync(
                iga,
                "request-submit",
                new
                {
                    id,
                    result = "Text",
                    rowVersion = version,
                }
            )
        );
        await PostAsync(anna, "request-accept", new { id, rowVersion = version });

        using var answer = await anna.SendAsync(HttpMethod.Get, $"{List}/{id}");
        var request = await answer.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        Assert.Equal("done", request.GetProperty("status").GetString());
        Assert.Equal("Text", request.GetProperty("result").GetString());
    }

    private static long Next(JsonElement answer) => answer.GetProperty("rowVersion").GetInt64();

    private static async Task<long> VersionAsync(Browser browser, Guid id)
    {
        using var answer = await browser.SendAsync(HttpMethod.Get, $"{List}/{id}");
        return Next(await answer.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken));
    }

    private static async Task<JsonElement> PostAsync(Browser browser, string operation, object body)
    {
        using var answer = await browser.SendAsync(HttpMethod.Post, $"/api/marketing/{operation}", body);
        Assert.Equal(HttpStatusCode.OK, answer.StatusCode);
        return await answer.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
    }
}
