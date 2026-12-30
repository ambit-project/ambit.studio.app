using System.Net;

namespace Studio.Gateway.Tests.Http;

public sealed class RequestLimitTests(TestDatabase database)
{
    /// <summary>One slow request, with one place for each address.</summary>
    [Fact]
    public async Task OneAddressGetsOnlyItsPlaces()
    {
        await using var system = new GatewaySite(database, ("REQUESTS_AT_ONCE_PER_ADDRESS", "1"));
        var slow = new SlowBody();
        var waiting = system.OpenBrowser().SendContentAsync(HttpMethod.Post, "/api/auth/sign-in", slow);
        // It has its place now, and waits for the rest of the body.
        await system.WaitForLogAsync("Executing endpoint 'HTTP: POST /api/auth/sign-in");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, await system.OpenBrowser().StatusOfAsync("/api/auth/me"));
        Assert.Equal(HttpStatusCode.OK, await system.OpenBrowser().StatusOfAsync("/health/live"));

        slow.Finish();
        (await waiting).Dispose();
        Assert.Equal(HttpStatusCode.Unauthorized, await system.OpenBrowser().StatusOfAsync("/api/auth/me"));
    }

    private sealed class SlowBody : HttpContent
    {
        private readonly TaskCompletionSource _finished = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public SlowBody() => Headers.ContentType = new("application/json");

        public void Finish() => _finished.SetResult();

        protected override async Task SerializeToStreamAsync(Stream stream, TransportContext? context)
        {
            await stream.WriteAsync("{"u8.ToArray());
            await stream.FlushAsync();
            await _finished.Task;
            await stream.WriteAsync("}"u8.ToArray());
        }

        protected override bool TryComputeLength(out long length)
        {
            length = 0;
            return false;
        }
    }
}
