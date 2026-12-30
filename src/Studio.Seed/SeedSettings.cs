using System.Globalization;
using Npgsql;

namespace Studio.Seed;

/// <summary>The same names as in the compose file.</summary>
internal sealed record SeedSettings(string Connection, string Password)
{
    private const int MinPassword = 12;

    /// <summary>The dates of the sample data are counted from it, so they always look current.</summary>
    public DateTime Now { get; init; } = TimeProvider.System.GetUtcNow().UtcDateTime;

    /// <summary>Of PBKDF2, as in the gateway. Only tests set less.</summary>
    public int PasswordIterations { get; init; } = 210_000;

    public static SeedSettings FromEnvironment()
    {
        // No default on purpose: accounts with a known password must never appear by accident.
        var password = Required("STUDIO_SEED_PASSWORD");
        if (password.Length < MinPassword)
        {
            throw new SeedException($"STUDIO_SEED_PASSWORD needs at least {MinPassword} characters.");
        }
        var port = Optional("DB_PORT", "7511");
        if (!ushort.TryParse(port, NumberStyles.None, CultureInfo.InvariantCulture, out var number))
        {
            throw new SeedException("DB_PORT is not a number of a port.");
        }
        return new SeedSettings(
            new NpgsqlConnectionStringBuilder
            {
                Host = Optional("DB_HOST", "127.0.0.1"),
                Port = number,
                Database = Optional("DB_NAME", "studio"),
                Username = "studio_migrator",
                Password = Required("DB_MIGRATOR_PASSWORD"),
            }.ConnectionString,
            password
        );
    }

    /// <summary>A record would print the passwords.</summary>
    public override string ToString() => nameof(SeedSettings);

    private static string Required(string name) =>
        Environment.GetEnvironmentVariable(name) is { Length: > 0 } value
            ? value
            : throw new SeedException($"Missing setting {name}.");

    private static string Optional(string name, string otherwise) =>
        Environment.GetEnvironmentVariable(name) is { Length: > 0 } value ? value : otherwise;
}
