extern alias Crm;
extern alias Delivery;
extern alias Gateway;

using System.Globalization;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Studio.Api.Tests;

/// <summary>One of the programs, started inside the test.</summary>
internal sealed class Service(IAsyncDisposable program, Func<HttpClient> createClient) : IAsyncDisposable
{
    public const string Gateway = "studio_gateway";
    public const string Crm = "studio_crm";
    public const string Delivery = "studio_delivery";

    /// <summary>By the role that it uses in the database.</summary>
    public static Service Start(string role, TestDatabase database, string password = TestDatabase.Password) =>
        role switch
        {
            Gateway => Start<Gateway::Program>(database, password),
            Crm => Start<Crm::Program>(database, password),
            Delivery => Start<Delivery::Program>(database, password),
            _ => throw new ArgumentOutOfRangeException(nameof(role), role, null),
        };

    public HttpClient CreateClient() => createClient();

    public ValueTask DisposeAsync() => program.DisposeAsync();

    private static Service Start<TProgram>(TestDatabase database, string password)
        where TProgram : class
    {
        var factory = new WebApplicationFactory<TProgram>().WithWebHostBuilder(host =>
            host.UseSetting("DB_HOST", database.Host)
                .UseSetting("DB_PORT", database.Port.ToString(CultureInfo.InvariantCulture))
                .UseSetting("DB_NAME", TestDatabase.Name)
                .UseSetting("DB_PASSWORD", password)
        );
        return new Service(factory, factory.CreateClient);
    }
}
