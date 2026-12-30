extern alias Crm;
extern alias Delivery;
extern alias Gateway;

using System.Globalization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace Studio.Api.Tests;

/// <summary>One of the programs, started inside the test.</summary>
internal sealed class Service(
    IAsyncDisposable program,
    Func<HttpClient> createClient,
    Func<HttpMessageHandler> createHandler
) : IAsyncDisposable
{
    public const string Gateway = "studio_gateway";
    public const string Crm = "studio_crm";
    public const string Delivery = "studio_delivery";

    /// <summary>By the role that it uses in the database.</summary>
    public static Service Start(
        string role,
        TestDatabase database,
        string password = TestDatabase.Password,
        Action<IServiceCollection>? replace = null,
        params (string Name, string Value)[] settings
    )
    {
        (string, string)[] all =
        [
            ("DB_HOST", database.Host),
            ("DB_PORT", database.Port.ToString(CultureInfo.InvariantCulture)),
            ("DB_NAME", TestDatabase.Name),
            ("DB_PASSWORD", password),
            // Tests check that passwords are compared, not that it is slow.
            ("PASSWORD_ITERATIONS", "1"),
            .. settings,
        ];
        return role switch
        {
            Gateway => Start<Gateway::Program>(all, replace),
            Crm => Start<Crm::Program>(all, replace),
            Delivery => Start<Delivery::Program>(all, replace),
            _ => throw new ArgumentOutOfRangeException(nameof(role), role, null),
        };
    }

    /// <summary>Straight to this program, as only the gateway can in a real network. Keeps no cookies.</summary>
    public HttpClient CreateClient() => createClient();

    public HttpMessageHandler CreateHandler() => createHandler();

    public ValueTask DisposeAsync() => program.DisposeAsync();

    private static Service Start<TProgram>((string Name, string Value)[] settings, Action<IServiceCollection>? replace)
        where TProgram : class
    {
        var factory = new WebApplicationFactory<TProgram>().WithWebHostBuilder(host =>
        {
            foreach (var (name, value) in settings)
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
}
