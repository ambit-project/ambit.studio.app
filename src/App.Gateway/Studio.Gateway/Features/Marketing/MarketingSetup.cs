using App.SqlContract;
using Studio.Gateway.Http;
using Studio.Shared.Sessions;

namespace Studio.Gateway.Features.Marketing;

/// <summary>
/// Requests for marketing. A small module with no work in the background, so it has no service of its own: the gateway makes
/// its API from the schema marketing_app. A wrong contract there stops the gateway, and with it signing in.
/// </summary>
internal static class MarketingSetup
{
    private const string Module = "marketing";

    extension(WebApplicationBuilder builder)
    {
        public void AddMarketing() =>
            builder.Services.AddSqlContract(options =>
            {
                options.Title = $"Studio {Module}";
                options.Modules.Add(new(Module));
            });
    }

    extension(WebApplication app)
    {
        /// <summary>Without the address for loading the contract again, because anybody can reach the gateway.</summary>
        public void MapMarketing()
        {
            app.MapSqlContract().RequirePermission("marketing.view");
            if (ApiDescription.IsShown(app.Configuration, app.Environment))
            {
                app.MapSqlContractDescription($"/openapi/{Module}.json");
            }
        }
    }
}
