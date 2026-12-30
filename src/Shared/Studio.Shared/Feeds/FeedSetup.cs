using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Studio.Shared.Feeds;

public static class FeedSetup
{
    extension(WebApplicationBuilder builder)
    {
        /// <summary>Copies it in the background, and shows in the health of the service when it stops coming.</summary>
        public void AddFeed(Feed feed)
        {
            builder.Services.AddSingleton(feed);
            builder.Services.TryAddSingleton<FeedReader>();
            // One for all feeds, also when this is called again.
            builder.Services.AddHostedService<FeedCopy>();
            builder
                .Services.AddHealthChecks()
                .Add(
                    new HealthCheckRegistration(
                        $"{feed.Name}-copy",
                        services => new FeedCheck(feed, services.GetRequiredService<FeedReader>()),
                        failureStatus: null,
                        tags: null
                    )
                );
        }
    }
}
