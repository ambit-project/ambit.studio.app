using Scalar.AspNetCore;

namespace Studio.Gateway.Http;

internal static class ApiDescription
{
    /// <summary>
    /// Always on for work on the code. Elsewhere it has to be asked for, because it shows strangers all that can be called.
    /// </summary>
    public static bool IsShown(IConfiguration configuration, IHostEnvironment environment) =>
        configuration.GetValue("API_DOCS", environment.IsDevelopment());

    extension(WebApplicationBuilder builder)
    {
        public void AddApiDescription() => builder.Services.AddOpenApi("gateway");
    }

    extension(WebApplication app)
    {
        /// <summary>
        /// One page, /scalar, for the gateway and the services. It calls the API with the session of the browser, so sign in
        /// first. The front end is generated from files in the repository, not from here.
        /// </summary>
        public void MapApiDescription()
        {
            if (!IsShown(app.Configuration, app.Environment))
            {
                return;
            }
            app.MapOpenApi();
            app.MapScalarApiReference(options =>
            {
                options.Title = "Ambit Studio API";
                options.AddDocument("crm", "CRM");
                options.AddDocument("presales", "Pre-sales");
                options.AddDocument("delivery", "Delivery");
                options.AddDocument("billing", "Billing");
                options.AddDocument("marketing", "Marketing");
                options.AddDocument("jobs", "Background tasks");
                options.AddDocument("audit", "Change history");
                options.AddDocument("gateway", "Sign-in and accounts");
                // Nothing from other servers and nothing sent to them. The security policy would stop it anyway.
                options.DefaultFonts = false;
                options.Telemetry = false;
                options.DisableAgent();
                options.DisableMcp();
                options.HideClientButton();
                // The bar for sharing and publishing at Scalar.
                options.ShowDeveloperTools = DeveloperToolsVisibility.Never;
                options.DynamicNonce = true;
            });
        }
    }
}
