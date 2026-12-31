using System.Collections.Concurrent;
using Microsoft.Extensions.DependencyInjection;
using Yarp.ReverseProxy.Forwarder;

namespace Studio.SystemTests.Support;

/// <summary>The gateway in front of all services, as in production, with everything that they log.</summary>
internal sealed class StudioSystem : Site
{
    private readonly ServiceLog _log = new();
    private readonly Service _crm;
    private readonly Service _delivery;
    private readonly Service _billing;
    private readonly Service _mcp;
    private readonly Service _gateway;

    /// <param name="database">Common to all of them.</param>
    /// <param name="silent">A service that takes a request and never answers.</param>
    public StudioSystem(TestDatabase database, string? silent = null)
        : base(database)
    {
        _crm = Programs.Start(Programs.Crm, database, replace: _log.Keep);
        _delivery = Programs.Start(Programs.Delivery, database, replace: _log.Keep);
        _billing = Programs.Start(Programs.Billing, database, replace: _log.Keep);
        _mcp = Programs.Start(
            Programs.Mcp,
            database,
            replace: services =>
            {
                _log.Keep(services);
                services.AddHttpClient("services").ConfigurePrimaryHttpMessageHandler(() => ByName(silent));
            },
            settings:
            [
                ("CRM_URL", "http://crm"),
                ("DELIVERY_URL", "http://delivery"),
                ("BILLING_URL", "http://billing"),
            ]
        );
        _gateway = Programs.Start(
            Programs.Gateway,
            database,
            replace: services =>
            {
                _log.Keep(services);
                services.AddSingleton<IForwarderHttpClientFactory>(new ToServices(this, silent));
                var reload = services
                    .AddHttpClient("contract-reload")
                    .ConfigurePrimaryHttpMessageHandler(() => ToService(silent));
                if (silent is not null)
                {
                    // Otherwise the test would wait as long as a real pipeline.
                    reload.ConfigureHttpClient(client => client.Timeout = TimeSpan.FromSeconds(3));
                }
            },
            settings:
            [
                ("CRM_URL", "http://crm"),
                ("DELIVERY_URL", "http://delivery"),
                ("BILLING_URL", "http://billing"),
                ("JOBS_URL", "http://jobs"),
                ("MCP_URL", "http://mcp"),
            ]
        );
    }

    public IEnumerable<string> Log => _log.Lines;

    protected override Service Gateway => _gateway;

    /// <summary>What the gateway has sent to the services, with all headers.</summary>
    public ConcurrentQueue<HttpRequestMessage> Forwarded { get; } = new();

    /// <summary>Past the gateway and the service for agents, as if one of them had let too much through.</summary>
    public async Task<(int Status, string Body)> AskCrmAsync(byte[] hash, string procedure, object body)
    {
        using var client = _crm.CreateClient();
        client.DefaultRequestHeaders.Add("X-Session-Hash", Convert.ToHexStringLower(hash));
        using var answer = await client.PostAsJsonAsync(
            $"/api/crm/{procedure}",
            body,
            TestContext.Current.CancellationToken
        );
        return ((int)answer.StatusCode, await answer.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }

    public override async ValueTask DisposeAsync()
    {
        await _gateway.DisposeAsync();
        await _mcp.DisposeAsync();
        await _crm.DisposeAsync();
        await _delivery.DisposeAsync();
        await _billing.DisposeAsync();
    }

    /// <summary>The services run inside the test, so there is no network between. The host is the name of the service.</summary>
    private Recorder ToService(string? silent) => new(Forwarded) { InnerHandler = ByName(silent) };

    private ByHost ByName(string? silent) =>
        new(host =>
            host == silent
                ? new SilentHandler()
                : host switch
                {
                    "crm" => _crm.CreateHandler(),
                    "delivery" => _delivery.CreateHandler(),
                    "billing" => _billing.CreateHandler(),
                    "mcp" => _mcp.CreateHandler(),
                    // The worker needs RabbitMQ, so it has tests of its own, and nobody answers here.
                    _ => new NobodyHandler(),
                }
        );

    private sealed class ToServices(StudioSystem system, string? silent) : IForwarderHttpClientFactory
    {
        public HttpMessageInvoker CreateClient(ForwarderHttpClientContext context) => new(system.ToService(silent));
    }

    private sealed class ByHost(Func<string, HttpMessageHandler> find) : HttpMessageHandler
    {
        private readonly ConcurrentDictionary<string, HttpMessageInvoker> _hosts = new();

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken
        ) =>
            _hosts
                .GetOrAdd(request.RequestUri!.Host, host => new HttpMessageInvoker(find(host)))
                .SendAsync(request, cancellationToken);
    }

    private sealed class SilentHandler : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken
        )
        {
            await Task.Delay(Timeout.Infinite, cancellationToken);
            throw new InvalidOperationException("Nobody gets here.");
        }
    }

    private sealed class NobodyHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken
        ) => throw new HttpRequestException($"Nobody answers at {request.RequestUri}.");
    }

    private sealed class Recorder(ConcurrentQueue<HttpRequestMessage> forwarded) : DelegatingHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken
        )
        {
            forwarded.Enqueue(request);
            return base.SendAsync(request, cancellationToken);
        }
    }
}
