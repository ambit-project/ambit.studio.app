using System.ComponentModel.DataAnnotations;
using Microsoft.Net.Http.Headers;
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
            string[] names = ["crm", "delivery", "billing", "jobs"];
            var isDescriptionShown = ApiDescription.IsShown(builder.Configuration, builder.Environment);
            builder
                .Services.AddReverseProxy()
                .LoadFromMemory(
                    [.. names.Select(RouteTo), .. isDescriptionShown ? names.Select(RouteToDescription) : []],
                    [
                        Cluster("crm", services.Crm),
                        Cluster("delivery", services.Delivery),
                        Cluster("billing", services.Billing),
                        Cluster("jobs", services.Jobs),
                    ]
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
    /// because the service would believe it.
    /// </summary>
    private static ValueTask SayWhoAsksAsync(RequestTransformContext context)
    {
        context.ProxyRequest.Headers.Remove(HeaderNames.Cookie);
        context.ProxyRequest.Headers.Remove(SessionHeader.Name);
        if (SessionCookie.ReadTokenHash(context.HttpContext.Request) is { } tokenHash)
        {
            context.ProxyRequest.Headers.Add(SessionHeader.Name, SessionHeader.Format(tokenHash));
        }
        return ValueTask.CompletedTask;
    }

    /// <summary>Asks for a session here too, so requests of strangers stop at the gateway.</summary>
    private static RouteConfig RouteTo(string service) =>
        new()
        {
            RouteId = service,
            ClusterId = service,
            Match = new RouteMatch { Path = $"/api/{service}/{{**rest}}" },
            AuthorizationPolicy = "default",
        };

    private static RouteConfig RouteToDescription(string service) =>
        new()
        {
            RouteId = $"{service}-description",
            ClusterId = service,
            Match = new RouteMatch { Path = $"/openapi/{service}.json" },
        };

    private static ClusterConfig Cluster(string service, string address) =>
        new()
        {
            ClusterId = service,
            Destinations = new Dictionary<string, DestinationConfig> { [service] = new() { Address = address } },
        };
}
