using System.Data;
using Dapper;
using Npgsql;

namespace Studio.Seed.Database;

/// <summary>
/// Connects as the role of the migrations, because only it may act as the owners. What it writes goes through the same
/// procedures as in the application, with the same row-level security.
/// </summary>
internal sealed class SeedDatabase : IAsyncDisposable
{
    public const string Auth = "auth_owner";
    public const string Audit = "audit_owner";
    public const string Crm = "crm_owner";
    public const string Delivery = "delivery_owner";
    public const string Billing = "billing_owner";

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
    public async Task WriteAsync(string owner, Guid actor, Func<SeedDatabase, Task> work)
    {
        // Rolled back when disposed without a commit.
        await using var transaction = await _connection.BeginTransactionAsync();
        await ActAsync(owner, actor);
        await work(this);
        await transaction.CommitAsync();
    }

    /// <summary>Until the end of the transaction.</summary>
    public async Task ActAsync(string owner, Guid actor)
    {
        await _connection.ExecuteAsync(
            "select set_config('app.actor_id', @actor, true)",
            new { actor = actor.ToString() }
        );
        await BecomeAsync(owner);
    }

    /// <summary>The name is one of the constants above, never a text from outside.</summary>
    public Task BecomeAsync(string owner) => _connection.ExecuteAsync($"set local role {owner}");

    public Task ExecuteAsync(string sql, object arguments) => _connection.ExecuteAsync(sql, arguments);

    public async Task<T> OneAsync<T>(string sql, object? arguments = null) =>
        await _connection.QuerySingleAsync<T>(sql, arguments);

    public async Task<List<T>> AllAsync<T>(string sql, object? arguments = null) =>
        (await _connection.QueryAsync<T>(sql, arguments)).AsList();

    /// <summary>For a procedure that gives back one value.</summary>
    public async Task<T> CallAsync<T>(string sql, object arguments) =>
        (await _connection.ExecuteScalarAsync<T>(sql, arguments, commandType: CommandType.Text))!;
}
