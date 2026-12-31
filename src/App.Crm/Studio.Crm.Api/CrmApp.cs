using App.Files;
using Studio.Crm.Api.Files;
using Studio.Shared.Database;
using Studio.Shared.Health;
using Studio.Shared.Http;
using Studio.Shared.Observability;
using Studio.Shared.Sessions;

namespace Studio.Crm.Api;

/// <summary>The service in steps. How a step works is in its own setup class.</summary>
internal static class CrmApp
{
    private const string View = "crm.view";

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
        builder.AddTelemetry("studio-crm");
        builder.AddDatabase("studio-crm");
        builder.AddHealth();
        builder.AddHttp();
        builder.AddServiceSessions();
        builder.Services.AddFiles();
        builder.AddServiceApi("crm", "presales");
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
        // Pre-sales has a door of its own, because crm.view shows all companies.
        app.MapServiceApi(("crm", View), ("presales", "prospects.view"));
        // The only ones written by hand, because a file does not come from the database.
        var files = app.MapGroup("/api/crm").RequirePermission(View);
        CompanyLogos.Map(files);
        OfferFiles.Map(files);
    }
}
