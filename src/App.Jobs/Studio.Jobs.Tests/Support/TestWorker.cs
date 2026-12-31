using System.Net;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Studio.Jobs.Worker.Messaging;
using Studio.Jobs.Worker.Tasks;
using Wolverine;

namespace Studio.Jobs.Tests.Support;

/// <summary>The real program, with kinds of tasks from the test.</summary>
public sealed class TestWorker : IAsyncDisposable
{
    private readonly ServiceLog _log = new();
    private readonly Service _service;
    private readonly HttpClient _http;
    private IServiceProvider _services = null!;

    public TestWorker(TestDatabase database, TestBroker broker, params TestHandler[] handlers)
        : this(database, broker, [], _ => { }, handlers) { }

    public TestWorker(
        TestDatabase database,
        TestBroker broker,
        (string Name, string Value)[] settings,
        Action<IServiceCollection> replace,
        params TestHandler[] handlers
    )
    {
        _service = Service.Start<Program>(
            database,
            replace: services =>
            {
                _log.Keep(services);
                foreach (var handler in handlers)
                {
                    services.AddSingleton<ITaskHandler>(handler);
                }
                replace(services);
                services.AddSingleton<IHostedService>(provider => new Finder(this, provider));
            },
            settings: [.. broker.Settings, .. settings]
        );
        // Starts it.
        _http = _service.CreateClient();
    }

    public Service Service => _service;

    public string Log => string.Join('\n', _log.Lines);

    public async Task<(HttpStatusCode, string)> HealthAsync(string name = "ready")
    {
        using var answer = await _http.GetAsync($"/health/{name}", TestContext.Current.CancellationToken);
        return (answer.StatusCode, await answer.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }

    /// <summary>Past the relay.</summary>
    public async Task SendAsync(RunTask message)
    {
        await using var scope = _services.CreateAsyncScope();
        await scope
            .ServiceProvider.GetRequiredService<IMessageBus>()
            .EndpointFor(new Uri("rabbitmq://queue/studio.documents"))
            .SendAsync(message);
    }

    public async ValueTask DisposeAsync()
    {
        _http.Dispose();
        await _service.DisposeAsync();
    }

    private sealed class Finder(TestWorker worker, IServiceProvider services) : IHostedService
    {
        public Task StartAsync(CancellationToken cancellationToken)
        {
            worker._services = services;
            return Task.CompletedTask;
        }

        public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
