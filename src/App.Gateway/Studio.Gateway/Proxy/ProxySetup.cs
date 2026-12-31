using System.ComponentModel.DataAnnotations;
using Microsoft.Net.Http.Headers;
using Studio.Gateway.Features.ApiKeys;
using Studio.Gateway.Http;
using Studio.Gateway.Sessions;
using Studio.Shared.Sessions;
using Yarp.ReverseProxy.Configuration;
using Yarp.ReverseProxy.Transforms;

namespace Studio.Gateway.Proxy;

internal sealed class ServicesOptions
{
    [ConfigurationKeyName("CRM_URL")]
    [Required, Url]
    // ReSharper disable once AutoPropertyCanBeMadeGetOnly.Global - filled from the configuration.
    public string Crm { get; init; } = "http://127.0.0.1:7513";

    [ConfigurationKeyName("DELIVERY_URL")]
    [Required, Url]
    // ReSharper disable once AutoPropertyCanBeMadeGetOnly.Global - filled from the configuration.
    public string Delivery { get; init; } = "http://127.0.0.1:7514";

    [ConfigurationKeyName("BILLING_URL")]
    [Required, Url]
    // ReSharper disable once AutoPropertyCanBeMadeGetOnly.Global - filled from the configuration.
    public string Billing { get; init; } = "http://127.0.0.1:7517";

    /// <summary>The worker. Here only what an administrator sees of it.</summary>
    [ConfigurationKeyName("JOBS_URL")]
    [Required, Url]
    // ReSharper disable once AutoPropertyCanBeMadeGetOnly.Global - filled from the configuration.
    public string Jobs { get; init; } = "http://127.0.0.1:7520";

    /// <summary>The service for agents. It has an address of its own and takes a key, so it is not among the others.</summary>
    [ConfigurationKeyName("MCP_URL")]
    [Required, Url]
    // ReSharper disable once AutoPropertyCanBeMadeGetOnly.Global - filled from the configuration.
    public string Mcp { get; init; } = "http://127.0.0.1:7521";

    public IReadOnlyList<(string Name, string Address)> All =>
        [("crm", Crm), ("delivery", Delivery), ("billing", Billing), ("jobs", Jobs)];
}

internal static class ProxySetup
{
    extension(WebApplicationBuilder builder)
    {
        public void AddServiceProxy()
        {
            builder
                .Services.AddOptions<ServicesOptions>()
                .Bind(builder.Configuration)
                .ValidateDataAnnotations()
                .ValidateOnStart();
            var services = builder.Configuration.Get<ServicesOptions>() ?? new ServicesOptions();
            // Each service has a module of its own name. The CRM has one more.
            List<(string Module, string Service)> modules =
            [
                .. services.All.Select(service => (service.Name, service.Name)),
                ("presales", "crm"),
            ];
            var isDescriptionShown = ApiDescription.IsShown(builder.Configuration, builder.Environment);
            builder
                .Services.AddReverseProxy()
                .LoadFromMemory(
                    [.. modules.Select(RouteTo), .. isDescriptionShown ? modules.Select(RouteToDescription) : []],
                    [.. services.All.Select(service => Cluster(service.Name, service.Address))]
                )
                .AddTransforms(context => context.AddRequestTransform(SayWhoAsksAsync));
        }
    }

    extension(WebApplication app)
    {
        public void MapServiceProxy() => app.MapReverseProxy();
    }

    /// <summary>
    /// The service gets the hash of the token and nothing else about the session. A hash sent from outside is thrown away,
    /// because the service would believe it. A key of a program stops here too: no service needs it.
    /// </summary>
    private static ValueTask SayWhoAsksAsync(RequestTransformContext context)
    {
        context.ProxyRequest.Headers.Remove(HeaderNames.Cookie);
        context.ProxyRequest.Headers.Remove(SessionHeader.Name);
        context.ProxyRequest.Headers.Remove(ApiKey.Header);
        context.ProxyRequest.Headers.Remove(HeaderNames.Authorization);
        if (SessionCookie.ReadTokenHash(context.HttpContext.Request) is { } tokenHash)
        {
            context.ProxyRequest.Headers.Add(SessionHeader.Name, SessionHeader.Format(tokenHash));
        }
        return ValueTask.CompletedTask;
    }

    /// <summary>Asks for a session here too, so requests of strangers stop at the gateway.</summary>
    private static RouteConfig RouteTo((string Module, string Service) to) =>
        new()
        {
            RouteId = to.Module,
            ClusterId = to.Service,
            Match = new RouteMatch { Path = $"/api/{to.Module}/{{**rest}}" },
            AuthorizationPolicy = "default",
        };

    private static RouteConfig RouteToDescription((string Module, string Service) to) =>
        new()
        {
            RouteId = $"{to.Module}-description",
            ClusterId = to.Service,
            Match = new RouteMatch { Path = $"/openapi/{to.Module}.json" },
        };

    private static ClusterConfig Cluster(string service, string address) =>
        new()
        {
            ClusterId = service,
            Destinations = new Dictionary<string, DestinationConfig> { [service] = new() { Address = address } },
        };
}
