using System.ComponentModel.DataAnnotations;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace Studio.Gateway.Http;

internal sealed class RequestLimitOptions
{
    [ConfigurationKeyName("REQUESTS_AT_ONCE")]
    [Range(1, 100_000)]
    // ReSharper disable once AutoPropertyCanBeMadeGetOnly.Global - filled from the configuration.
    public int RequestsAtOnce { get; init; } = 200;
}

/// <summary>
/// Refuses requests above the limit at once. Without it everybody in a crowd would wait for a connection to the database for
/// seconds, only to be refused.
/// </summary>
internal sealed class RequestLimit(IOptions<RequestLimitOptions> options) : IConfigureOptions<RateLimiterOptions>
{
    public void Configure(RateLimiterOptions limiter)
    {
        limiter.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, bool>(PlacesFor);
        limiter.OnRejected = async (rejected, _) =>
        {
            rejected.HttpContext.Response.Headers.RetryAfter = "1";
            await TypedResults
                .Problem(
                    statusCode: StatusCodes.Status503ServiceUnavailable,
                    detail: "The service is busy. Try again in a moment."
                )
                .ExecuteAsync(rejected.HttpContext);
        };
    }

    /// <summary>Health checks always get an answer, or a busy program would look like a broken one.</summary>
    private RateLimitPartition<bool> PlacesFor(HttpContext context) =>
        context.Request.Path.StartsWithSegments("/api")
            ? RateLimitPartition.GetConcurrencyLimiter(true, _ => new ConcurrencyLimiterOptions
            {
                PermitLimit = options.Value.RequestsAtOnce,
                QueueLimit = 0,
            })
            : RateLimitPartition.GetNoLimiter(false);
}

internal static class RequestLimitSetup
{
    extension(WebApplicationBuilder builder)
    {
        /// <summary>Used by the rate limiter of the framework.</summary>
        public void AddRequestLimit()
        {
            builder
                .Services.AddOptions<RequestLimitOptions>()
                .Bind(builder.Configuration)
                .ValidateDataAnnotations()
                .ValidateOnStart();
            builder.Services.AddRateLimiter();
            builder.Services.AddSingleton<IConfigureOptions<RateLimiterOptions>, RequestLimit>();
        }
    }
}
