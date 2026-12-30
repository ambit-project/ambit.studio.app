using System.Net;
using System.Text.Json;

namespace Studio.Gateway.Tests.Accounts;

public sealed class AccountsTests(TestDatabase database) : IAsyncLifetime
{
    private readonly GatewaySite _system = new(database);

    public ValueTask InitializeAsync() => ValueTask.CompletedTask;

    public ValueTask DisposeAsync() => _system.DisposeAsync();

    private async Task<Browser> AdministratorAsync() =>
        await _system.SignInAsync(await _system.AddPersonAsync("admin"));

    private static async Task<JsonElement> JsonAsync(HttpResponseMessage answer, HttpStatusCode expected)
    {
        using (answer)
        {
            Assert.Equal(expected, answer.StatusCode);
            return await answer.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        }
    }

    [Fact]
    public async Task ARefusalOfTheDatabaseHasATextAndAField()
    {
        var admin = await AdministratorAsync();
        var taken = await _system.AddPersonAsync("sales");

        var problem = await JsonAsync(
            await admin.SendAsync(
                HttpMethod.Post,
                "/api/accounts",
                new
                {
                    taken.Login,
                    name = "X",
                    roles = new[] { "sales" },
                }
            ),
            HttpStatusCode.Conflict
        );

        Assert.Equal("U1902", problem.GetProperty("dbError").GetString());
        Assert.Equal("This login is already taken.", problem.GetProperty("detail").GetString());
        Assert.Equal("""{"login":["This login is already taken."]}""", problem.GetProperty("errors").GetRawText());
    }

    [Fact]
    public async Task OnlyAnAdministratorSeesAccounts()
    {
        var browser = await _system.SignInAsync(await _system.AddPersonAsync("sales_manager", "delivery"));

        Assert.Equal(HttpStatusCode.Forbidden, await browser.StatusOfAsync("/api/accounts"));
    }
}
