using System.Net;
using System.Text.Json;

namespace Studio.Api.Tests;

public sealed class SignInTests(TestDatabase database) : IAsyncLifetime
{
    private const string Path = "/api/auth/sign-in";

    private readonly StudioSystem _system = new(database);

    public ValueTask InitializeAsync() => ValueTask.CompletedTask;

    public ValueTask DisposeAsync() => _system.DisposeAsync();

    private async Task<(HttpStatusCode Status, string Body)> TryAsync(string login, string password)
    {
        using var answer = await _system.OpenBrowser().SendAsync(HttpMethod.Post, Path, new { login, password });
        return (answer.StatusCode, await answer.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task AllRefusalsLookTheSame()
    {
        var person = await _system.AddPersonAsync("sales");
        var blocked = await _system.AddPersonAsync("sales");
        await using var admin = await database.OpenAsync("postgres");
        await admin.ActAsAsync(blocked.Id);
        await admin.ExecuteAsync($"update auth.users set is_active = false where id = '{blocked.Id}'");

        var wrong = await TryAsync(person.Login, "wrong");
        var unknown = await TryAsync($"nobody-{person.Id}", StudioSystem.Password);
        var locked = await TryAsync(blocked.Login, StudioSystem.Password);

        Assert.Equal(HttpStatusCode.Unauthorized, wrong.Status);
        Assert.Equal(Without(wrong.Body, "traceId"), Without(unknown.Body, "traceId"));
        Assert.Equal(Without(wrong.Body, "traceId"), Without(locked.Body, "traceId"));
    }

    [Fact]
    public async Task FiveWrongPasswordsPauseOnlyThisLogin()
    {
        var anna = await _system.AddPersonAsync("sales");
        var ewa = await _system.AddPersonAsync("sales");
        for (var i = 0; i < 5; i++)
        {
            await TryAsync(anna.Login.ToUpperInvariant(), "wrong");
        }

        Assert.Equal(HttpStatusCode.Unauthorized, (await TryAsync(anna.Login, StudioSystem.Password)).Status);
        Assert.Equal(HttpStatusCode.NoContent, (await TryAsync(ewa.Login, StudioSystem.Password)).Status);

        await using var admin = await database.OpenAsync("postgres");
        await admin.ExecuteAsync(
            $"update auth.sign_in_attempts set attempted_at = attempted_at - interval '15 minutes' where lower(login) = '{anna.Login}'"
        );
        Assert.Equal(HttpStatusCode.NoContent, (await TryAsync(anna.Login, StudioSystem.Password)).Status);
    }

    [Fact]
    public async Task AGoodPasswordStartsTheCountAgain()
    {
        var anna = await _system.AddPersonAsync("sales");
        for (var round = 0; round < 2; round++)
        {
            for (var i = 0; i < 4; i++)
            {
                await TryAsync(anna.Login, "wrong");
            }
            Assert.Equal(HttpStatusCode.NoContent, (await TryAsync(anna.Login, StudioSystem.Password)).Status);
        }
    }

    [Fact]
    public async Task ManyFailuresFromOneAddressStopIt()
    {
        for (var i = 0; i < 20; i++)
        {
            Assert.Equal(HttpStatusCode.Unauthorized, (await TryAsync($"nobody-{Guid.NewGuid()}", "x")).Status);
        }

        var person = await _system.AddPersonAsync("sales");
        using var answer = await _system
            .OpenBrowser()
            .SendAsync(HttpMethod.Post, Path, new { person.Login, StudioSystem.Password });
        Assert.Equal(HttpStatusCode.TooManyRequests, answer.StatusCode);
        Assert.Equal(TimeSpan.FromMinutes(1), answer.Headers.RetryAfter!.Delta);
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("""{"login":null,"password":"x"}""")]
    [InlineData("""{"login":"a","password":5}""")]
    public async Task ABodyWithoutAFieldIsRefused(string body)
    {
        using var answer = await _system
            .OpenBrowser()
            .SendAsync(HttpMethod.Post, Path, JsonSerializer.Deserialize<JsonElement>(body));

        Assert.Equal(HttpStatusCode.BadRequest, answer.StatusCode);
    }

    [Fact]
    public async Task ACharacterThatCannotBeSavedIsRefused() =>
        Assert.Equal(HttpStatusCode.BadRequest, (await TryAsync("a\0b", "x")).Status);

    private static string Without(string json, string field)
    {
        var fields = JsonSerializer.Deserialize<SortedDictionary<string, JsonElement>>(json)!;
        fields.Remove(field);
        return JsonSerializer.Serialize(fields);
    }
}
