using Studio.Mcp.Services;
using Studio.Mcp.Tools;
using Studio.Shared.Database;
using Studio.Shared.Health;
using Studio.Shared.Http;
using Studio.Shared.Observability;
using Studio.Shared.Sessions;

namespace Studio.Mcp;

/// <summary>The service in steps. How a step works is in its own setup class.</summary>
internal static class McpApp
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
        builder.AddTelemetry("studio-mcp");
        // Only to learn whose key it is.
        builder.AddDatabase("studio-mcp");
        builder.AddHealth();
        builder.AddHttp();
        builder.AddServiceSessions();
        builder.AddServiceClient();
        builder.AddTools();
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
        app.MapTools();
    }
}
