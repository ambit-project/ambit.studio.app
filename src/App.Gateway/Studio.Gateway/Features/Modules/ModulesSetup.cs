using App.SqlContract;
using Studio.Gateway.Http;
using Studio.Shared.Sessions;

namespace Studio.Gateway.Features.Modules;

/// <summary>
/// Small modules with no work in the background, so they have no service of their own: the gateway makes their API from the
/// schemas marketing_app and audit_app. A wrong contract there stops the gateway, and with it signing in.
/// </summary>
internal static class ModulesSetup
{
    /// <summary>Each with the permission that lets a person in. What else is needed, the database checks by itself.</summary>
    private static readonly (string Name, string Permission)[] Modules =
    [
        ("marketing", "marketing.view"),
        ("audit", "audit.view"),
    ];

    extension(WebApplicationBuilder builder)
    {
        public void AddModules() =>
            builder.Services.AddSqlContract(options =>
            {
                foreach (var (name, _) in Modules)
                {
                    options.Modules.Add(new(name) { Title = $"Studio {name}" });
                }
            });
    }

    extension(WebApplication app)
    {
        /// <summary>Without the address for loading the contract again, because anybody can reach the gateway.</summary>
        public void MapModules()
        {
            var isShown = ApiDescription.IsShown(app.Configuration, app.Environment);
            foreach (var (name, permission) in Modules)
            {
                app.MapSqlContract(name).RequirePermission(permission);
                if (isShown)
                {
                    app.MapSqlContractDescription($"/openapi/{name}.json", name);
                }
            }
        }
    }
}
