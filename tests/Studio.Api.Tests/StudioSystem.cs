using System.Collections.Concurrent;
using System.Net;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Yarp.ReverseProxy.Forwarder;

namespace Studio.Api.Tests;

/// <summary>The gateway in front of both services, as in production, with everything that they log.</summary>
internal sealed class StudioSystem : IAsyncDisposable
{
    public const string Password = "correct horse battery";

    private readonly Service _crm;
    private readonly Service _delivery;
    private readonly Service _gateway;
    private readonly TestDatabase _database;

    public StudioSystem(TestDatabase database, params (string Name, string Value)[] settings)
    {
        _database = database;
        _crm = Service.Start(Service.Crm, database, replace: KeepLog);
        _delivery = Service.Start(Service.Delivery, database, replace: KeepLog);
        _gateway = Service.Start(
            Service.Gateway,
            database,
            replace: services =>
            {
                KeepLog(services);
                services.AddSingleton<IForwarderHttpClientFactory>(new ToServices(this));
            },
            settings: settings
        );
    }

    public ConcurrentQueue<string> Log { get; } = new();

    /// <summary>What the gateway has sent to the services, with all headers.</summary>
    public ConcurrentQueue<HttpRequestMessage> Forwarded { get; } = new();

    public Browser OpenBrowser() => new(_gateway.CreateClient());

    public async Task<Browser> SignInAsync(Person person, string password = Password)
    {
        var browser = OpenBrowser();
        using var answer = await browser.SendAsync(
            HttpMethod.Post,
            "/api/auth/sign-in",
            new { person.Login, Password = password }
        );
        Assert.Equal(HttpStatusCode.NoContent, answer.StatusCode);
        return browser;
    }

    /// <summary>With the password above, and without a session from the browser.</summary>
    public Task<Person> AddPersonAsync(params string[] roles) => _database.AddPersonAsync(roles, Hashes.Of(Password));

    public async ValueTask DisposeAsync()
    {
        await _gateway.DisposeAsync();
        await _crm.DisposeAsync();
        await _delivery.DisposeAsync();
    }

    private void KeepLog(IServiceCollection services) =>
        services.AddLogging(logging => logging.SetMinimumLevel(LogLevel.Trace).AddProvider(new Lines(Log)));

    /// <summary>The services run inside the test, so there is no network between.</summary>
    private sealed class ToServices(StudioSystem system) : IForwarderHttpClientFactory
    {
        public HttpMessageInvoker CreateClient(ForwarderHttpClientContext context) =>
            new(
                new Recorder(system.Forwarded)
                {
                    InnerHandler = (context.ClusterId == "crm" ? system._crm : system._delivery).CreateHandler(),
                }
            );
    }

    private sealed class Recorder(ConcurrentQueue<HttpRequestMessage> forwarded) : DelegatingHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken
        )
        {
            forwarded.Enqueue(request);
            return base.SendAsync(request, cancellationToken);
        }
    }

    private sealed class Lines(ConcurrentQueue<string> log) : ILoggerProvider, ILogger
    {
        public ILogger CreateLogger(string categoryName) => this;

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter
        ) => log.Enqueue($"{formatter(state, exception)} {exception}");

        public void Dispose() { }
    }
}

internal static class Hashes
{
    private static readonly Microsoft.AspNetCore.Identity.PasswordHasher<object> Hasher = new(
        Microsoft.Extensions.Options.Options.Create(
            new Microsoft.AspNetCore.Identity.PasswordHasherOptions { IterationCount = 1 }
        )
    );

    public static string Of(string password) => Hasher.HashPassword(password, password);
}

/// <summary>Remembers the session cookie and says, like a browser on our page, where a change comes from.</summary>
internal sealed class Browser(HttpClient client)
{
    private const string Cookie = "__Host-studio.session";

    public string? Token { get; private set; }

    public Task<HttpResponseMessage> SendAsync(
        HttpMethod method,
        string path,
        object? body = null,
        params (string Name, string? Value)[] headers
    ) => SendContentAsync(method, path, body is null ? null : JsonContent.Create(body), headers);

    public async Task<HttpResponseMessage> SendContentAsync(
        HttpMethod method,
        string path,
        HttpContent? content,
        params (string Name, string? Value)[] headers
    )
    {
        using var request = new HttpRequestMessage(method, path);
        request.Content = content;
        request.Headers.Add("Sec-Fetch-Site", "same-origin");
        if (Token is not null)
        {
            request.Headers.Add("Cookie", $"{Cookie}={Token}");
        }
        foreach (var (name, value) in headers)
        {
            request.Headers.Remove(name);
            if (value is not null)
            {
                request.Headers.Add(name, value);
            }
        }
        var answer = await client.SendAsync(request, TestContext.Current.CancellationToken);
        if (answer.Headers.TryGetValues("Set-Cookie", out var cookies))
        {
            var value = cookies.Single().Split(';')[0][(Cookie.Length + 1)..];
            Token = value == "" ? null : value;
        }
        return answer;
    }

    /// <summary>With another token, as if the cookie was kept from before.</summary>
    public Browser WithToken(string? token) => new(client) { Token = token };

    public async Task<HttpStatusCode> StatusOfAsync(string path)
    {
        using var answer = await SendAsync(HttpMethod.Get, path);
        return answer.StatusCode;
    }
}
