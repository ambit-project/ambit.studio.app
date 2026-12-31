using Dapper;
using Npgsql;

namespace Studio.Shared.Sessions;

/// <summary>Every program asks the database by itself, at every request. So signing out works everywhere at once.</summary>
internal sealed class SessionStore(NpgsqlDataSource db)
{
    private const string Columns = "user_id as id, login, name, must_change_password, permissions";

    /// <summary>Null when the session is not valid.</summary>
    public async Task<CurrentUser?> FindAsync(byte[] tokenHash, bool prolong, CancellationToken cancellationToken)
    {
        // Only the gateway has the right to prolong.
        var sql = prolong
            ? $"select {Columns} from auth_internal.session_use(@tokenHash)"
            : $"select {Columns}, is_agent, is_read_only from auth_internal.session_find(@tokenHash)";
        await using var connection = await db.OpenConnectionAsync(cancellationToken);
        var row = await connection.QuerySingleOrDefaultAsync<Row>(
            new CommandDefinition(sql, new { tokenHash }, cancellationToken: cancellationToken)
        );
        return row is null
            ? null
            : new CurrentUser(row.Id, row.Login, row.Name, row.MustChangePassword, row.Permissions)
            {
                IsAgent = row.IsAgent,
                IsReadOnly = row.IsReadOnly,
            };
    }

    private sealed class Row
    {
        public Guid Id { get; init; }
        public string Login { get; init; } = "";
        public string Name { get; init; } = "";
        public bool MustChangePassword { get; init; }
        public string[] Permissions { get; init; } = [];
        public bool IsAgent { get; init; }
        public bool IsReadOnly { get; init; }
    }
}
