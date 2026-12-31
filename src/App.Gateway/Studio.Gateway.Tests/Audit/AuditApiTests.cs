using System.Net;
using System.Text.Json;

namespace Studio.Gateway.Tests.Audit;

/// <summary>The second module of the gateway. Its permission is another one than that of marketing.</summary>
public sealed class AuditApiTests(TestDatabase database) : IAsyncLifetime
{
    private readonly GatewaySite _site = new(database);

    public ValueTask InitializeAsync() => ValueTask.CompletedTask;

    public ValueTask DisposeAsync() => _site.DisposeAsync();

    [Theory]
    [InlineData("admin", HttpStatusCode.OK)]
    [InlineData("sales", HttpStatusCode.Forbidden)]
    [InlineData("sales_manager", HttpStatusCode.Forbidden)]
    [InlineData("delivery", HttpStatusCode.Forbidden)]
    [InlineData("accountant", HttpStatusCode.Forbidden)]
    [InlineData("marketing", HttpStatusCode.Forbidden)]
    public async Task TheHistoryIsOnlyForAdministrators(string role, HttpStatusCode expected)
    {
        var browser = await _site.SignInAsync(await _site.AddPersonAsync(role));
        foreach (var address in (string[])["changes", "people", "changes-count", "operation?changeId=1"])
        {
            Assert.Equal(expected, await browser.StatusOfAsync($"/api/audit/{address}"));
        }
    }

    [Fact]
    public async Task AStrangerIsAskedToSignIn() =>
        Assert.Equal(HttpStatusCode.Unauthorized, await _site.OpenBrowser().StatusOfAsync("/api/audit/changes"));

    /// <summary>The account is new, so its history has both what is followed and what is a secret.</summary>
    [Fact]
    public async Task ASecretIsNowhereInTheHistory()
    {
        var admin = await _site.SignInAsync(await _site.AddPersonAsync("admin"));
        var person = await database.AddPersonAsync(["sales"]);
        await using var owner = await database.OpenAsync("postgres");
        await owner.ActAsAsync(person.Id);
        await owner.ExecuteAsync(
            "update auth.users set name = 'Anna', password_hash = 'a-secret-hash' where id = @id",
            new { id = person.Id }
        );

        using var answer = await admin.SendAsync(HttpMethod.Get, $"/api/audit/changes?rowId={person.Id}&pageSize=200");
        var text = await answer.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        var items = JsonElement.Parse(text).GetProperty("items").EnumerateArray().ToList();

        Assert.Contains(items, item => item.GetProperty("recordName").GetString() == "Anna");
        Assert.DoesNotContain("password_hash", text, StringComparison.Ordinal);
        Assert.DoesNotContain("a-secret-hash", text, StringComparison.Ordinal);
    }
}
