using System.Globalization;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Studio.Testing.Database;

namespace Studio.Testing.Http;

/// <summary>One of the programs, started inside the test.</summary>
public sealed class Service(
    IAsyncDisposable program,
    Func<HttpClient> createClient,
    Func<HttpMessageHandler> createHandler
) : IAsyncDisposable
{
    public static Service Start<TProgram>(
        TestDatabase database,
        string password = TestDatabase.Password,
        Action<IServiceCollection>? replace = null,
        params (string Name, string Value)[] settings
    )
        where TProgram : class
    {
        (string Name, string Value)[] all =
        [
            ("DB_HOST", database.Host),
            ("DB_PORT", database.Port.ToString(CultureInfo.InvariantCulture)),
            ("DB_NAME", TestDatabase.Name),
            ("DB_PASSWORD", password),
            // Tests check that passwords are compared, not that it is slow.
            ("PASSWORD_ITERATIONS", "1"),
            // Nobody answers there. A test that needs files gives the address of its own storage.
            ("FILES_URL", "http://127.0.0.1:1"),
            ("FILES_BUCKET", "none"),
            ("FILES_ACCESS_KEY", "none"),
            ("FILES_SECRET_KEY", "none"),
            ("PDF_URL", "http://127.0.0.1:1"),
            ("MAIL_HOST", "127.0.0.1"),
            ("MAIL_PORT", "1"),
            ("MAIL_FROM", "sales@acme.example"),
            .. settings,
        ];
        var factory = new WebApplicationFactory<TProgram>().WithWebHostBuilder(host =>
        {
            foreach (var (name, value) in all)
            {
                host.UseSetting(name, value);
            }
            host.ConfigureServices(services => replace?.Invoke(services));
        });
        var options = new WebApplicationFactoryClientOptions
        {
            // Otherwise a secure cookie would not come back.
            BaseAddress = new Uri("https://localhost"),
            HandleCookies = false,
            AllowAutoRedirect = false,
        };
        return new Service(factory, () => factory.CreateClient(options), () => factory.Server.CreateHandler());
    }

    /// <summary>Straight to this program, as only the gateway can in a real network. Keeps no cookies.</summary>
    public HttpClient CreateClient() => createClient();

    public HttpMessageHandler CreateHandler() => createHandler();

    public ValueTask DisposeAsync() => program.DisposeAsync();
}
