using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Studio.Shared.Health;

public static class HealthSetup
{
    /// <summary>Everything about health is under this address, which traces leave out.</summary>
    internal const string Path = "/health";

    extension(WebApplicationBuilder builder)
    {
        public void AddHealth() => builder.Services.AddHealthChecks().AddCheck<DatabaseCheck>("database");
    }

    extension(IEndpointRouteBuilder routes)
    {
        /// <summary>The answer is one word, without the reason, because the gateway shows it to everyone.</summary>
        public void MapHealth()
        {
            routes.MapHealthChecks($"{Path}/live", new HealthCheckOptions { Predicate = _ => false });
            routes.MapHealthChecks($"{Path}/ready");
        }
    }
}
