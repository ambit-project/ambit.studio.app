using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Configuration;

namespace Studio.Shared.Database;

// ReSharper disable AutoPropertyCanBeMadeGetOnly.Global - filled from the configuration.

/// <summary>The names of the settings are the same as in the compose file, which gives them to the container.</summary>
internal sealed class DatabaseOptions
{
    [ConfigurationKeyName("DB_HOST")]
    [Required]
    public string Host { get; init; } = "127.0.0.1";

    [ConfigurationKeyName("DB_PORT")]
    [Range(1, 65535)]
    public int Port { get; init; } = 7511;

    [ConfigurationKeyName("DB_NAME")]
    [Required]
    public string Name { get; init; } = "studio";

    [ConfigurationKeyName("DB_PASSWORD")]
    [Required]
    public string Password { get; init; } = "";

    [ConfigurationKeyName("DB_POOL_SIZE")]
    [Range(1, 1000)]
    public int PoolSize { get; init; } = 20;
}
