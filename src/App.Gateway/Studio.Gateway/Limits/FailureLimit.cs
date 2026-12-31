using System.Globalization;
using System.Net;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Studio.Gateway.Limits;

/// <summary>
/// Counts failed attempts from one address. Kept in memory, so an attempt costs the database nothing. Each thing that can be
/// guessed has a counter of its own.
/// </summary>
internal abstract class FailureLimit : IDisposable
{
    private const int Failures = 20;

    /// <summary>The window moves in such steps, so sooner nothing changes.</summary>
    private static readonly TimeSpan Step = TimeSpan.FromMinutes(1);

    private const int Steps = 15;

    private readonly PartitionedRateLimiter<IPAddress> _failures = PartitionedRateLimiter.Create<IPAddress, IPAddress>(
        client => RateLimitPartition.GetSlidingWindowLimiter(client, _ => new SlidingWindowRateLimiterOptions
            {
                PermitLimit = Failures,
                Window = Step * Steps,
                SegmentsPerWindow = Steps,
            })
    );

    /// <summary>
    /// An answer when there were too many. Only asks: attempts sent at once may all pass here before the first of them fails,
    /// so a few more than the limit are possible.
    /// </summary>
    public ProblemHttpResult? Refuse(HttpContext context)
    {
        using var lease = _failures.AttemptAcquire(ClientOf(context), 0);
        if (lease.IsAcquired)
        {
            return null;
        }
        context.Response.Headers.RetryAfter = Step.TotalSeconds.ToString(CultureInfo.InvariantCulture);
        return TypedResults.Problem(
            statusCode: StatusCodes.Status429TooManyRequests,
            detail: "Too many failed attempts from your network. Try again in a few minutes."
        );
    }

    public void Failed(HttpContext context) => _failures.AttemptAcquire(ClientOf(context)).Dispose();

    public void Dispose() => _failures.Dispose();

    private static IPAddress ClientOf(HttpContext context) => ClientAddress.Counted(context.Connection.RemoteIpAddress);
}
