using Studio.Billing.Api.Copies;
using Studio.Shared.Database;
using Studio.Shared.Health;
using Studio.Shared.Http;
using Studio.Shared.Observability;
using Studio.Shared.Sessions;

namespace Studio.Billing.Api;

/// <summary>The service in steps. How a step works is in its own setup class.</summary>
internal static class BillingApp
{
    public static async Task RunAsync(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);
        AddParts(builder);

        var app = builder.Build();
        UsePipeline(app);
        MapEndpoints(app);

        await app.RunAsync();
    }

    private static void AddParts(WebApplicationBuilder builder)
    {
        builder.AddTelemetry("studio-billing");
        builder.AddDatabase("studio_billing");
        builder.AddHealth();
        builder.AddHttp();
        builder.AddServiceSessions();
        builder.AddServiceApi("billing");
        // A charge needs its client, so clients come first.
        builder.AddClientFeed();
        builder.AddChargeFeed();
    }

    /// <summary>The order matters.</summary>
    private static void UsePipeline(WebApplication app)
    {
        app.UseErrors();
        app.UseAuthentication();
        app.UseAuthorization();
    }

    private static void MapEndpoints(WebApplication app)
    {
        app.MapHealth();
        app.MapServiceApi("billing", permission: "billing.view");
    }
}
