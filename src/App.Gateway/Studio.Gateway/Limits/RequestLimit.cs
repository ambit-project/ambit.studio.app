using System.ComponentModel.DataAnnotations;
using System.Net;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.Extensions.Options;
using Studio.Gateway.Features.Agents;

namespace Studio.Gateway.Limits;

internal sealed class RequestLimitOptions
{
    [ConfigurationKeyName("REQUESTS_AT_ONCE")]
    [Range(1, 100_000)]
    // ReSharper disable once AutoPropertyCanBeMadeGetOnly.Global - filled from the configuration.
    public int RequestsAtOnce { get; init; } = 200;

    /// <summary>Far more than one browser needs, but many people may share the address of their company.</summary>
    [ConfigurationKeyName("REQUESTS_AT_ONCE_PER_ADDRESS")]
    [Range(1, 100_000)]
    // ReSharper disable once AutoPropertyCanBeMadeGetOnly.Global - filled from the configuration.
    public int RequestsAtOncePerAddress { get; init; } = 40;
}

/// <summary>
/// Refuses requests above the limit at once. Without it everybody in a crowd would wait for a connection to the database for
/// seconds, only to be refused. One address gets only a part of the places, so it cannot take them all from the others.
/// </summary>
internal sealed class RequestLimit(IOptions<RequestLimitOptions> options) : IConfigureOptions<RateLimiterOptions>
{
    public void Configure(RateLimiterOptions limiter)
    {
        limiter.GlobalLimiter = PartitionedRateLimiter.CreateChained(
            PartitionedRateLimiter.Create<HttpContext, IPAddress>(PlacesForAddress),
            PartitionedRateLimiter.Create<HttpContext, bool>(PlacesForAll)
        );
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

    private RateLimitPartition<IPAddress> PlacesForAddress(HttpContext context) =>
        IsLimited(context)
            ? RateLimitPartition.GetConcurrencyLimiter(ClientAddress.Counted(context.Connection.RemoteIpAddress), _ =>
                Places(options.Value.RequestsAtOncePerAddress)
            )
            // Not None, which is the key of clients without an address: a key keeps the limiter that it got first.
            : RateLimitPartition.GetNoLimiter(IPAddress.Any);

    private RateLimitPartition<bool> PlacesForAll(HttpContext context) =>
        IsLimited(context)
            ? RateLimitPartition.GetConcurrencyLimiter(true, _ => Places(options.Value.RequestsAtOnce))
            : RateLimitPartition.GetNoLimiter(false);

    private static ConcurrencyLimiterOptions Places(int count) => new() { PermitLimit = count, QueueLimit = 0 };

    /// <summary>Health checks always get an answer, or a busy program would look like a broken one.</summary>
    private static bool IsLimited(HttpContext context) =>
        context.Request.Path.StartsWithSegments("/api") || context.Request.Path.StartsWithSegments(AgentAddress.Path);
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
            // Whoever sends or reads slower than this is disconnected, so a slow client does not keep its place for long.
            // The biggest answer is a file of 10 MB.
            builder.WebHost.ConfigureKestrel(server =>
            {
                server.Limits.MinRequestBodyDataRate = new MinDataRate(1024, TimeSpan.FromSeconds(5));
                server.Limits.MinResponseDataRate = new MinDataRate(16 * 1024, TimeSpan.FromSeconds(10));
            });
            builder.Services.AddRateLimiter();
            builder.Services.AddSingleton<IConfigureOptions<RateLimiterOptions>, RequestLimit>();
        }
    }
}
