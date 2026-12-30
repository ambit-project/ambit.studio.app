using JasperFx.CodeGeneration;
using Npgsql;
using Studio.Jobs.Worker.Tasks;
using Wolverine;
using Wolverine.ErrorHandling;
using Wolverine.RabbitMQ;

namespace Studio.Jobs.Worker.Messaging;

internal static class MessagingSetup
{
    /// <summary>The name of its traces and metrics.</summary>
    public const string Telemetry = "Wolverine";

    /// <summary>The same as in <c>jobs.task_kinds</c>. Each is read by itself, so slow mail holds up no documents.</summary>
    private static readonly string[] Queues = ["studio.documents", "studio.mail"];

    extension(WebApplicationBuilder builder)
    {
        /// <summary>Wolverine keeps nothing in the database. That a task is not lost, is the job of <c>jobs.tasks</c>.</summary>
        public void AddMessaging()
        {
            builder
                .Services.AddOptions<RabbitMqOptions>()
                .Bind(builder.Configuration)
                .ValidateDataAnnotations()
                .ValidateOnStart();
            var rabbitMq = builder.Configuration.Get<RabbitMqOptions>() ?? new RabbitMqOptions();
            builder.Host.UseWolverine(wolverine =>
            {
                wolverine.ApplicationAssembly = typeof(MessagingSetup).Assembly;
                wolverine.Discovery.DisableConventionalDiscovery().IncludeType(typeof(RunTaskHandler));
                // From Internal/Generated, the same here, in tests and in the image. It needs no compiler, and does not start
                // when the code is missing.
                wolverine.CodeGeneration.TypeLoadMode = TypeLoadMode.Static;
                // The runner has a shorter limit of its own.
                wolverine.DefaultExecutionTimeout = TaskRunner.Limit + TimeSpan.FromSeconds(30);
                // How long a task may go on after the worker was asked to stop. An interrupted one is started again later.
                wolverine.Durability.DrainTimeout = TimeSpan.FromSeconds(5);
                Connect(wolverine, rabbitMq);
                HandleErrors(wolverine);
            });
            builder.Services.AddSingleton<MessagePublisher>();
            // After Wolverine, because it sends through it.
            builder.Services.AddHostedService<Relay>();
            builder.Services.AddHealthChecks().AddCheck<RelayCheck>("tasks-relay");
        }
    }

    private static void Connect(WolverineOptions wolverine, RabbitMqOptions options)
    {
        wolverine
            .UseRabbitMq(factory =>
            {
                factory.HostName = options.Host;
                factory.Port = options.Port;
                factory.UserName = options.User;
                factory.Password = options.Password;
            })
            .AutoProvision()
            // Nobody asks and waits for an answer.
            .DisableSystemRequestReplyQueueDeclaration()
            // Off by default. Without them a message counts as sent as soon as it leaves this process.
            .ConfigureChannelCreation(channel =>
            {
                channel.PublisherConfirmationsEnabled = true;
                channel.PublisherConfirmationTrackingEnabled = true;
            })
            // They keep every message on the disk. A classic queue would lose ours when RabbitMQ restarts.
            .UseQuorumQueues();
        foreach (var queue in Queues)
        {
            // Inline: confirmed to RabbitMQ after the work, and sent without a buffer in memory.
            wolverine.ListenToRabbitQueue(queue).ProcessInline();
        }
    }

    private static void HandleErrors(WolverineOptions wolverine)
    {
        // By default it would try three times in memory, drop the message, and tell nobody.
        wolverine
            .SendingFailure.OnException<Exception>()
            .CustomAction(
                (_, sending, exception) =>
                {
                    if (sending.Envelope?.Message is RunTask message)
                    {
                        message.SendingError = exception;
                    }
                    return ValueTask.CompletedTask;
                },
                "Tell the relay"
            );
        // Only when the database does not answer, because the runner writes down everything else. The database sends the task
        // again later, so the message is not needed any more.
        wolverine
            .Policies.OnException<NpgsqlException>()
            .RetryWithCooldown(TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(5))
            .Then.Discard();
    }
}
