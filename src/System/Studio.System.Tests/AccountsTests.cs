using System.Net;
using System.Text.Json;

namespace Studio.SystemTests;

/// <summary>What happens in the services when an account changes.</summary>
public sealed class AccountsTests(TestDatabase database) : IAsyncLifetime
{
    private readonly StudioSystem _system = new(database);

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

    private static async Task<JsonElement> FindAsync(Browser admin, Guid id)
    {
        var all = await JsonAsync(await admin.SendAsync(HttpMethod.Get, "/api/accounts"), HttpStatusCode.OK);
        return all.EnumerateArray().Single(account => account.GetProperty("id").GetGuid() == id);
    }

    [Fact]
    public async Task ANewPersonFirstChangesTheTemporaryPassword()
    {
        var admin = await AdministratorAsync();
        var login = $"new-{Guid.NewGuid():N}";
        var created = await JsonAsync(
            await admin.SendAsync(
                HttpMethod.Post,
                "/api/accounts",
                new
                {
                    login,
                    name = "Ewa",
                    roles = new[] { "sales_manager" },
                }
            ),
            HttpStatusCode.OK
        );
        var temporary = created.GetProperty("temporaryPassword").GetString()!;
        var ewa = await _system.SignInAsync(new Person(created.GetProperty("id").GetGuid(), login, []), temporary);

        var me = await JsonAsync(await ewa.SendAsync(HttpMethod.Get, "/api/auth/me"), HttpStatusCode.OK);
        Assert.True(me.GetProperty("mustChangePassword").GetBoolean());
        Assert.Equal(0, me.GetProperty("permissions").GetArrayLength());
        Assert.Equal(HttpStatusCode.Forbidden, await ewa.StatusOfAsync("/api/crm/anything"));

        using var changed = await ewa.SendAsync(
            HttpMethod.Put,
            "/api/auth/password",
            new { currentPassword = temporary, newPassword = SamplePassword.Value }
        );
        Assert.Equal(HttpStatusCode.NoContent, changed.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, await ewa.StatusOfAsync("/api/crm/anything"));

        var account = await FindAsync(admin, created.GetProperty("id").GetGuid());
        Assert.False(account.GetProperty("mustChangePassword").GetBoolean());
        Assert.Equal(JsonValueKind.String, account.GetProperty("lastSignInAt").ValueKind);
        Assert.Equal("""["sales_manager"]""", account.GetProperty("roles").GetRawText());
    }

    [Fact]
    public async Task BlockingWorksAtOnceEverywhere()
    {
        var admin = await AdministratorAsync();
        var person = await _system.AddPersonAsync("sales_manager");
        var browser = await _system.SignInAsync(person);
        var rowVersion = (await FindAsync(admin, person.Id)).GetProperty("rowVersion").GetInt64();

        using var blocked = await admin.SendAsync(
            HttpMethod.Post,
            $"/api/accounts/{person.Id}/block",
            new { rowVersion }
        );

        Assert.Equal(HttpStatusCode.NoContent, blocked.StatusCode);
        foreach (
            var path in (string[])
                [
                    "/api/auth/me",
                    "/api/crm/anything",
                    "/api/presales/anything",
                    "/api/delivery/anything",
                    "/api/billing/anything",
                    "/api/jobs/anything",
                    "/api/marketing/anything",
                    "/api/audit/anything",
                ]
        )
        {
            Assert.Equal(HttpStatusCode.Unauthorized, await browser.StatusOfAsync(path));
        }
        // The version is not valid any more.
        var problem = await JsonAsync(
            await admin.SendAsync(HttpMethod.Post, $"/api/accounts/{person.Id}/unblock", new { rowVersion }),
            HttpStatusCode.Conflict
        );
        Assert.Equal("U1901", problem.GetProperty("dbError").GetString());
    }

    [Fact]
    public async Task ATakenRoleStopsWorkingWithTheNextRequest()
    {
        var admin = await AdministratorAsync();
        var person = await _system.AddPersonAsync("sales");
        var browser = await _system.SignInAsync(person);
        var rowVersion = (await FindAsync(admin, person.Id)).GetProperty("rowVersion").GetInt64();

        using var changed = await admin.SendAsync(
            HttpMethod.Put,
            $"/api/accounts/{person.Id}",
            new
            {
                rowVersion,
                person.Login,
                name = "Changed",
                roles = new[] { "delivery" },
            }
        );

        Assert.Equal(HttpStatusCode.NoContent, changed.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, await browser.StatusOfAsync("/api/crm/anything"));
        Assert.Equal(HttpStatusCode.NotFound, await browser.StatusOfAsync("/api/delivery/anything"));
    }
}
