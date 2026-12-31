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
    private readonly Service _gateway;

    public StudioSystem(TestDatabase database)
        : base(database)
    {
        _crm = Programs.Start(Programs.Crm, database, replace: _log.Keep);
        _delivery = Programs.Start(Programs.Delivery, database, replace: _log.Keep);
        _billing = Programs.Start(Programs.Billing, database, replace: _log.Keep);
        _gateway = Programs.Start(Programs.Gateway, database, replace: services =>
        {
            _log.Keep(services);
            services.AddSingleton<IForwarderHttpClientFactory>(new ToServices(this));
        });
    }

    public IEnumerable<string> Log => _log.Lines;

    protected override Service Gateway => _gateway;

    /// <summary>What the gateway has sent to the services, with all headers.</summary>
    public ConcurrentQueue<HttpRequestMessage> Forwarded { get; } = new();

    public override async ValueTask DisposeAsync()
    {
        await _gateway.DisposeAsync();
        await _crm.DisposeAsync();
        await _delivery.DisposeAsync();
        await _billing.DisposeAsync();
    }

    /// <summary>The services run inside the test, so there is no network between.</summary>
    private sealed class ToServices(StudioSystem system) : IForwarderHttpClientFactory
    {
        public HttpMessageInvoker CreateClient(ForwarderHttpClientContext context) =>
            new(
                new Recorder(system.Forwarded)
                {
                    InnerHandler = context.ClusterId switch
                    {
                        "crm" => system._crm.CreateHandler(),
                        "delivery" => system._delivery.CreateHandler(),
                        "billing" => system._billing.CreateHandler(),
                        // The worker needs RabbitMQ, so it has tests of its own, and nobody answers here.
                        _ => new NobodyHandler(),
                    },
                }
            );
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
