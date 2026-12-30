extern alias Billing;
extern alias Crm;
extern alias Delivery;
extern alias Gateway;

using Microsoft.Extensions.DependencyInjection;

namespace Studio.SystemTests.Support;

/// <summary>All programs, by the role that each uses in the database.</summary>
internal static class Programs
{
    public const string Gateway = "studio_gateway";
    public const string Crm = "studio_crm";
    public const string Delivery = "studio_delivery";
    public const string Billing = "studio_billing";

    public static Service Start(
        string role,
        TestDatabase database,
        string password = TestDatabase.Password,
        Action<IServiceCollection>? replace = null
    ) =>
        role switch
        {
            Gateway => Service.Start<Gateway::Program>(database, password, replace),
            Crm => Service.Start<Crm::Program>(database, password, replace),
            Delivery => Service.Start<Delivery::Program>(database, password, replace),
            Billing => Service.Start<Billing::Program>(database, password, replace),
            _ => throw new ArgumentOutOfRangeException(nameof(role), role, null),
        };
}
