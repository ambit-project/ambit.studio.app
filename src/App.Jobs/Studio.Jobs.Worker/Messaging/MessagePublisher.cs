using Wolverine;

namespace Studio.Jobs.Worker.Messaging;

/// <summary>RabbitMQ does not have the message, or has not said that it does.</summary>
internal sealed class NotSentException(Exception inner) : Exception("RabbitMQ has not confirmed the message.", inner);

/// <summary>Sends and waits until RabbitMQ confirms.</summary>
internal sealed class MessagePublisher(IServiceScopeFactory scopes)
{
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(5);

    public async Task PublishAsync(string queue, RunTask message, CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var bus = scope.ServiceProvider.GetRequiredService<IMessageBus>();
        try
        {
            await bus.EndpointFor(new Uri($"rabbitmq://queue/{queue}"))
                .SendAsync(message)
                .AsTask()
                .WaitAsync(Limit, cancellationToken);
        }
        catch (TimeoutException exception)
        {
            throw new NotSentException(exception);
        }
        // Wolverine returns as if all went well. The reason comes from the rule in MessagingSetup.
        if (message.SendingError is { } error)
        {
            throw new NotSentException(error);
        }
    }
}
