using System.Net;
using System.Text.Json;

namespace Studio.Gateway.Tests.SigningIn;

public sealed class SignInTests(TestDatabase database) : IAsyncLifetime
{
    private const string Path = "/api/auth/sign-in";

    private readonly GatewaySite _system = new(database);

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
        var unknown = await TryAsync($"nobody-{person.Id}", SamplePassword.Value);
        var locked = await TryAsync(blocked.Login, SamplePassword.Value);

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

        Assert.Equal(HttpStatusCode.Unauthorized, (await TryAsync(anna.Login, SamplePassword.Value)).Status);
        Assert.Equal(HttpStatusCode.NoContent, (await TryAsync(ewa.Login, SamplePassword.Value)).Status);

        await using var admin = await database.OpenAsync("postgres");
        await admin.ExecuteAsync(
            $"update auth.sign_in_attempts set attempted_at = attempted_at - interval '15 minutes' where lower(login) = '{anna.Login}'"
        );
        Assert.Equal(HttpStatusCode.NoContent, (await TryAsync(anna.Login, SamplePassword.Value)).Status);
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
            Assert.Equal(HttpStatusCode.NoContent, (await TryAsync(anna.Login, SamplePassword.Value)).Status);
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
            .SendAsync(HttpMethod.Post, Path, new { person.Login, Password = SamplePassword.Value });
        Assert.Equal(HttpStatusCode.TooManyRequests, answer.StatusCode);
        Assert.Equal(TimeSpan.FromMinutes(1), answer.Headers.RetryAfter!.Delta);
    }

    [Fact]
    public async Task WrongPasswordsInAPasswordChangeCountToo()
    {
        var person = await _system.AddPersonAsync("sales");
        var browser = await _system.SignInAsync(person);
        for (var i = 0; i < 5; i++)
        {
            using var answer = await browser.SendAsync(
                HttpMethod.Put,
                "/api/auth/password",
                new { currentPassword = "wrong", newPassword = "another long password" }
            );
            Assert.Equal(HttpStatusCode.BadRequest, answer.StatusCode);
        }

        Assert.Equal(HttpStatusCode.Unauthorized, (await TryAsync(person.Login, SamplePassword.Value)).Status);
    }

    [Fact]
    public async Task AnotherPageCannotSignAnybodyIn()
    {
        var person = await _system.AddPersonAsync("sales");
        using var answer = await _system
            .OpenBrowser()
            .SendAsync(
                HttpMethod.Post,
                Path,
                new { person.Login, Password = SamplePassword.Value },
                ("Sec-Fetch-Site", "cross-site"),
                ("Origin", "https://elsewhere.example")
            );

        Assert.Equal(HttpStatusCode.Forbidden, answer.StatusCode);
    }

    /// <summary>One slow request, with one place for each address.</summary>
    [Fact]
    public async Task OneAddressGetsOnlyItsPlaces()
    {
        await using var system = new GatewaySite(database, ("REQUESTS_AT_ONCE_PER_ADDRESS", "1"));
        var slow = new SlowBody();
        var waiting = system.OpenBrowser().SendContentAsync(HttpMethod.Post, Path, slow);
        await slow.Started;

        // The body is sent before the server gets to the request, so the place may still be free for a moment.
        var status = HttpStatusCode.Unauthorized;
        for (var i = 0; i < 100 && status == HttpStatusCode.Unauthorized; i++)
        {
            await Task.Delay(20, TestContext.Current.CancellationToken);
            status = await system.OpenBrowser().StatusOfAsync("/api/auth/me");
        }
        Assert.Equal(HttpStatusCode.ServiceUnavailable, status);
        Assert.Equal(HttpStatusCode.OK, await system.OpenBrowser().StatusOfAsync("/health/live"));

        slow.Finish();
        (await waiting).Dispose();
        Assert.Equal(HttpStatusCode.Unauthorized, await system.OpenBrowser().StatusOfAsync("/api/auth/me"));
    }

    private sealed class SlowBody : HttpContent
    {
        private readonly TaskCompletionSource _started = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource _finished = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public SlowBody() => Headers.ContentType = new("application/json");

        public Task Started => _started.Task;

        public void Finish() => _finished.SetResult();

        protected override async Task SerializeToStreamAsync(Stream stream, TransportContext? context)
        {
            await stream.WriteAsync("{"u8.ToArray());
            await stream.FlushAsync();
            _started.SetResult();
            await _finished.Task;
            await stream.WriteAsync("}"u8.ToArray());
        }

        protected override bool TryComputeLength(out long length)
        {
            length = 0;
            return false;
        }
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
