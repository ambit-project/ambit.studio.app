using App.SqlContract;
using Microsoft.AspNetCore.Builder;
using Studio.Shared.Sessions;

namespace Studio.Shared.Http;

/// <summary>A service writes no endpoints by hand, except for files. Its API is what the database has in the schema of the service.</summary>
public static class ServiceApi
{
    extension(WebApplicationBuilder builder)
    {
        /// <summary>From the schema <c>crm_app</c> for the module <c>crm</c>. Most services have one module.</summary>
        public void AddServiceApi(params string[] modules) =>
            builder.Services.AddSqlContract(options =>
            {
                options.IsReadOnly = context => CurrentUser.MayOnlyRead(context.User);
                // For the history of changes.
                options.Settings["app.source"] = context => CurrentUser.IsByAgent(context.User) ? "agent" : null;
                foreach (var module in modules)
                {
                    options.Modules.Add(new(module) { Title = $"Studio {module}" });
                }
            });
    }

    extension(WebApplication app)
    {
        /// <summary>
        /// The permission is asked for here once, so no endpoint can forget it. What else is needed, the database checks by
        /// itself.
        /// </summary>
        public void MapServiceApi(params (string Module, string Permission)[] modules)
        {
            // Nobody from outside gets to this one and to the descriptions. The gateway passes on /api, and a description only when
            // it is told to.
            app.MapSqlContractReload("/internal/sql-contract/reload");
            foreach (var (module, permission) in modules)
            {
                app.MapSqlContract(module).RequirePermission(permission);
                app.MapSqlContractDescription($"/openapi/{module}.json", module);
            }
        }
    }
}
