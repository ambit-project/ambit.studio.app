using System.ComponentModel.DataAnnotations;

namespace Studio.Jobs.Worker.Messaging;

// ReSharper disable AutoPropertyCanBeMadeGetOnly.Global - filled from the configuration.

/// <summary>The names of the settings are the same as in the compose file, which gives them to the container.</summary>
internal sealed class RabbitMqOptions
{
    [ConfigurationKeyName("RABBITMQ_HOST")]
    [Required]
    public string Host { get; init; } = "127.0.0.1";

    [ConfigurationKeyName("RABBITMQ_PORT")]
    [Range(1, 65535)]
    public int Port { get; init; } = 5672;

    [ConfigurationKeyName("RABBITMQ_USER")]
    [Required]
    public string User { get; init; } = "studio";

    [ConfigurationKeyName("RABBITMQ_PASSWORD")]
    [Required]
    public string Password { get; init; } = "";
}
