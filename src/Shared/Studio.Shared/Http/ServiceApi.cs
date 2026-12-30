using App.SqlContract;
using Microsoft.AspNetCore.Builder;
using Studio.Shared.Sessions;

namespace Studio.Shared.Http;

/// <summary>A service writes no endpoints by hand, except for files. Its API is what the database has in the schema of the service.</summary>
public static class ServiceApi
{
    extension(WebApplicationBuilder builder)
    {
        /// <summary>From the schema <c>crm_app</c> for the service <c>crm</c>.</summary>
        public void AddServiceApi(string service) =>
            builder.Services.AddSqlContract(options =>
            {
                options.Title = $"Studio {service}";
                options.Modules.Add(new(service));
            });
    }

    extension(WebApplication app)
    {
        /// <summary>
        /// The permission is asked for here once, so no endpoint can forget it. What else is needed, the database checks by
        /// itself.
        /// </summary>
        public void MapServiceApi(string service, string permission)
        {
            app.MapSqlContract().RequirePermission(permission);
            // Nobody from outside gets to these two. The gateway passes on /api, and the description only when it is told to.
            app.MapSqlContractReload("/internal/sql-contract/reload");
            app.MapSqlContractDescription($"/openapi/{service}.json");
        }
    }
}
