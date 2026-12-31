using App.Files;
using Studio.Gateway.Features.Accounts;
using Studio.Gateway.Features.Agents;
using Studio.Gateway.Features.ApiKeys;
using Studio.Gateway.Features.ContractReload;
using Studio.Gateway.Features.Marketing;
using Studio.Gateway.Features.Modules;
using Studio.Gateway.Features.Profiles;
using Studio.Gateway.Features.SigningIn;
using Studio.Gateway.Http;
using Studio.Gateway.Limits;
using Studio.Gateway.Proxy;
using Studio.Gateway.Sessions;
using Studio.Shared.Database;
using Studio.Shared.Health;
using Studio.Shared.Http;
using Studio.Shared.Observability;

namespace Studio.Gateway;

/// <summary>The gateway in steps. How a step works is in its own setup class.</summary>
internal static class GatewayApp
{
    public static async Task RunAsync(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);
        AddParts(builder);

        var app = builder.Build();
        UsePipeline(app);
        MapEndpoints(app);

        // Before the first request, because until then nobody could sign in.
        await app.CreateFirstAdministratorAsync();
        await app.RunAsync();
    }

    private static void AddParts(WebApplicationBuilder builder)
    {
        builder.AddTelemetry("studio-gateway");
        builder.AddDatabase("studio-gateway");
        builder.AddHealth();
        // Before the errors of the database, which would take a storage that is down for a database that is down.
        builder.Services.AddFiles();
        builder.AddHttp();
        builder.AddApiDescription();
        builder.AddTrustedProxies();
        builder.AddRequestLimit();
        builder.AddSameOrigin();
        builder.AddBrowserSessions();
        builder.AddSigningIn();
        builder.AddAccounts();
        builder.AddApiKeys();
        builder.AddProfiles();
        builder.AddModules();
        builder.AddRequestFiles();
        builder.AddServiceProxy();
        builder.AddAgents();
        builder.AddContractReload();
    }

    /// <summary>The order matters.</summary>
    private static void UsePipeline(WebApplication app)
    {
        // First: everything after it sees the address of the browser, not of a proxy.
        app.UseForwardedHeaders();
        app.UseSecurityHeaders();
        app.UseErrors();
        // Before the session is checked, so a crowd or a foreign page does not even reach the database.
        app.UseRateLimiter();
        app.UseSameOrigin();
        app.UseAuthentication();
        app.UseAuthorization();
    }

    private static void MapEndpoints(WebApplication app)
    {
        app.MapHealth();
        app.MapApiDescription();
        app.MapSigningIn();
        app.MapAccounts();
        app.MapApiKeys();
        app.MapProfiles();
        app.MapModules();
        app.MapRequestFiles();
        app.MapServiceProxy();
        app.MapAgents();
        app.MapContractReload();
        app.MapUnknownApi();
        app.MapWebPages();
    }
}
