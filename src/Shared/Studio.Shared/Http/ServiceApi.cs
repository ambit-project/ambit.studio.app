using App.SqlContract;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Hosting;
using Studio.Shared.Sessions;

namespace Studio.Shared.Http;

/// <summary>A service has no endpoints written by hand. Its API is what the database has in the schema of the service.</summary>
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
            // The gateway passes on only /api, so nobody from outside gets here.
            app.MapSqlContractReload("/internal/sql-contract/reload");
            if (app.Environment.IsDevelopment())
            {
                app.MapSqlContractDescription($"/openapi/{service}.json");
            }
        }
    }
}
