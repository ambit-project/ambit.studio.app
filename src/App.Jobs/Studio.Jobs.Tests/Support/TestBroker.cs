using System.Globalization;
using Testcontainers.RabbitMq;

namespace Studio.Jobs.Tests.Support;

public sealed class TestBroker : IAsyncLifetime
{
    private const string Name = "studio";
    private const string Password = "test";

    private readonly RabbitMqContainer _rabbitMq = new RabbitMqBuilder("rabbitmq:4.4.2-management")
        .WithUsername(Name)
        .WithPassword(Password)
        .Build();

    /// <summary>For the configuration of the program.</summary>
    public (string Name, string Value)[] Settings =>
        [
            ("RABBITMQ_HOST", _rabbitMq.Hostname),
            ("RABBITMQ_PORT", _rabbitMq.GetMappedPublicPort(5672).ToString(CultureInfo.InvariantCulture)),
            ("RABBITMQ_USER", Name),
            ("RABBITMQ_PASSWORD", Password),
        ];

    public async ValueTask InitializeAsync() => await _rabbitMq.StartAsync();

    public ValueTask DisposeAsync() => _rabbitMq.DisposeAsync();

    /// <summary>Not the container, because it would come back with another port.</summary>
    public Task StopAsync() => ControlAsync("stop_app");

    public Task StartAsync() => ControlAsync("start_app");

    private async Task ControlAsync(string command)
    {
        var result = await _rabbitMq.ExecAsync(["rabbitmqctl", "-q", command]);
        Assert.True(result.ExitCode == 0, result.Stderr);
    }
}
