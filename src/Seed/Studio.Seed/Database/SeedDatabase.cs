using System.Data;
using Dapper;
using Npgsql;

namespace Studio.Seed.Database;

/// <summary>
/// Connects as the role of the migrations, because only it may act as the owner. What it writes goes through the same
/// procedures as in the application, with the same row-level security.
/// </summary>
internal sealed class SeedDatabase : IAsyncDisposable
{
    private const string Owner = "app_owner";

    private readonly NpgsqlConnection _connection;

    private SeedDatabase(NpgsqlConnection connection) => _connection = connection;

    public static async Task<SeedDatabase> OpenAsync(SeedSettings settings)
    {
        var connection = new NpgsqlConnection(settings.Connection);
        await connection.OpenAsync();
        return new SeedDatabase(connection);
    }

    public ValueTask DisposeAsync() => _connection.DisposeAsync();

    /// <summary>All of the work succeeds, or none of it.</summary>
    public async Task WriteAsync(Guid actor, Func<SeedDatabase, Task> work)
    {
        // Rolled back when disposed without a commit.
        await using var transaction = await _connection.BeginTransactionAsync();
        await _connection.ExecuteAsync($"set local role {Owner}");
        await ActAsync(actor);
        await work(this);
        await transaction.CommitAsync();
    }

    /// <summary>Until the end of the transaction.</summary>
    public Task ActAsync(Guid actor) =>
        _connection.ExecuteAsync("select set_config('app.actor_id', @actor, true)", new { actor = actor.ToString() });

    public Task ExecuteAsync(string sql, object arguments) => _connection.ExecuteAsync(sql, arguments);

    public async Task<T> OneAsync<T>(string sql, object? arguments = null) =>
        await _connection.QuerySingleAsync<T>(sql, arguments);

    public async Task<List<T>> AllAsync<T>(string sql, object? arguments = null) =>
        (await _connection.QueryAsync<T>(sql, arguments)).AsList();

    /// <summary>For a procedure that gives back one value.</summary>
    public async Task<T> CallAsync<T>(string sql, object arguments) =>
        (await _connection.ExecuteScalarAsync<T>(sql, arguments, commandType: CommandType.Text))!;
}
