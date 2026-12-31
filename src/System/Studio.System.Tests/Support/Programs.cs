extern alias Billing;
extern alias Crm;
extern alias Delivery;
extern alias Gateway;
extern alias Mcp;

using Microsoft.Extensions.DependencyInjection;

namespace Studio.SystemTests.Support;

/// <summary>All programs, by the name that each has in the database.</summary>
internal static class Programs
{
    public const string Gateway = "studio-gateway";
    public const string Crm = "studio-crm";
    public const string Delivery = "studio-delivery";
    public const string Billing = "studio-billing";
    public const string Mcp = "studio-mcp";

    public static Service Start(
        string service,
        TestDatabase database,
        string password = TestDatabase.Password,
        Action<IServiceCollection>? replace = null,
        params (string Name, string Value)[] settings
    ) =>
        service switch
        {
            Gateway => Service.Start<Gateway::Program>(database, password, replace, settings),
            Crm => Service.Start<Crm::Program>(database, password, replace, settings),
            Delivery => Service.Start<Delivery::Program>(database, password, replace, settings),
            Billing => Service.Start<Billing::Program>(database, password, replace, settings),
            Mcp => Service.Start<Mcp::Program>(database, password, replace, settings),
            _ => throw new ArgumentOutOfRangeException(nameof(service), service, null),
        };
}
