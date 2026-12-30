using Npgsql;

namespace Studio.Seed.Tests;

public sealed class SeededDatabase : IAsyncLifetime
{
    private const string Password = "a-sample-password";

    private readonly TestDatabase _database = new();

    public string FirstOutput { get; private set; } = "";

    public async ValueTask InitializeAsync()
    {
        await _database.InitializeAsync();
        FirstOutput = await SeedAsync();
    }

    public ValueTask DisposeAsync() => _database.DisposeAsync();

    public Task<NpgsqlConnection> OpenAsync(string role) => _database.OpenAsync(role);

    /// <summary>In the middle of a month, so that the test does not depend on the day of the run.</summary>
    private static DateTime Now => new(2026, 12, 15, 11, 0, 0, DateTimeKind.Utc);

    public async Task<string> SeedAsync()
    {
        await using var output = new StringWriter();
        await using var errors = new StringWriter();
        var connection = new NpgsqlConnectionStringBuilder
        {
            Host = _database.Host,
            Port = _database.Port,
            Database = TestDatabase.Name,
            Username = "studio_migrator",
            Password = TestDatabase.Password,
            Pooling = false,
        }.ConnectionString;
        var exitCode = await SeedApp.RunAsync(
            () => new SeedSettings(connection, Password) { Now = Now, PasswordIterations = 1000 },
            output,
            errors
        );
        Assert.True(exitCode == 0, errors.ToString());
        return output.ToString().ReplaceLineEndings("\n");
    }
}
