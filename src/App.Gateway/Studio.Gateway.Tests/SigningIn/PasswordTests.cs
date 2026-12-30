using System.Net;
using System.Text.Json;

namespace Studio.Gateway.Tests.SigningIn;

public sealed class PasswordTests(TestDatabase database) : IAsyncLifetime
{
    private readonly GatewaySite _system = new(database);

    public ValueTask InitializeAsync() => ValueTask.CompletedTask;

    public ValueTask DisposeAsync() => _system.DisposeAsync();

    private static async Task<JsonElement> JsonAsync(HttpResponseMessage answer, HttpStatusCode expected)
    {
        using (answer)
        {
            Assert.Equal(expected, answer.StatusCode);
            return await answer.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        }
    }

    [Fact]
    public async Task ChangingThePasswordEndsOnlyTheOtherSessions()
    {
        var person = await _system.AddPersonAsync("sales");
        var here = await _system.SignInAsync(person);
        var there = await _system.SignInAsync(person);

        using var changed = await here.SendAsync(
            HttpMethod.Put,
            "/api/auth/password",
            new { currentPassword = SamplePassword.Value, newPassword = "another long password" }
        );

        Assert.Equal(HttpStatusCode.NoContent, changed.StatusCode);
        Assert.Equal(HttpStatusCode.OK, await here.StatusOfAsync("/api/auth/me"));
        Assert.Equal(HttpStatusCode.Unauthorized, await there.StatusOfAsync("/api/auth/me"));
        await _system.SignInAsync(person, "another long password");
    }

    [Theory]
    [InlineData("wrong", "another long password", "currentPassword")]
    [InlineData(SamplePassword.Value, "short", "newPassword")]
    [InlineData(SamplePassword.Value, SamplePassword.Value, "newPassword")]
    public async Task AWrongPasswordPointsAtTheField(string current, string replacement, string field)
    {
        var browser = await _system.SignInAsync(await _system.AddPersonAsync("sales"));

        var problem = await JsonAsync(
            await browser.SendAsync(
                HttpMethod.Put,
                "/api/auth/password",
                new { currentPassword = current, newPassword = replacement }
            ),
            HttpStatusCode.BadRequest
        );

        Assert.Equal(field, Assert.Single(problem.GetProperty("errors").EnumerateObject()).Name);
    }
}
