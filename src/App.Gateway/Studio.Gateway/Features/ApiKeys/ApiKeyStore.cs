using Dapper;
using Npgsql;
using Studio.Shared.Database;

namespace Studio.Gateway.Features.ApiKeys;

/// <summary>The rules and the permission are in the procedures. A refusal comes as an exception and becomes an answer.</summary>
internal sealed class ApiKeyStore(NpgsqlDataSource db)
{
    public Task<IReadOnlyList<ApiKeyResponse>> ListAsync(Guid actor, CancellationToken cancellationToken) =>
        db.RunAsAsync<IReadOnlyList<ApiKeyResponse>>(
            actor,
            async connection =>
                [
                    .. (
                        await connection.QueryAsync<Row>(
                            new CommandDefinition(
                                "select * from auth_internal.api_key_list()",
                                cancellationToken: cancellationToken
                            )
                        )
                    ).Select(row => row.ToResponse()),
                ],
            cancellationToken
        );

    public Task<Guid> CreateAsync(
        Guid actor,
        string name,
        int days,
        byte[] hash,
        string beginning,
        CancellationToken cancellationToken
    ) =>
        db.RunAsAsync(
            actor,
            connection =>
                connection.ExecuteScalarAsync<Guid>(
                    new CommandDefinition(
                        "call auth_internal.api_key_create(@name, @days, @hash, @beginning, null)",
                        new
                        {
                            name,
                            days,
                            hash,
                            beginning,
                        },
                        cancellationToken: cancellationToken
                    )
                ),
            cancellationToken
        );

    public Task RevokeAsync(Guid actor, Guid id, CancellationToken cancellationToken) =>
        db.RunAsAsync(
            actor,
            connection =>
                connection.ExecuteAsync(
                    new CommandDefinition(
                        "call auth_internal.api_key_revoke(@id)",
                        new { id },
                        cancellationToken: cancellationToken
                    )
                ),
            cancellationToken
        );

    /// <summary>Null for every key that does not work, whatever the reason. Nobody is signed in here.</summary>
    public async Task<UsedApiKey?> UseAsync(byte[] hash, string permission, CancellationToken cancellationToken)
    {
        await using var connection = await db.OpenConnectionAsync(cancellationToken);
        return await connection.QuerySingleOrDefaultAsync<UsedApiKey>(
            new CommandDefinition(
                "select id, name from auth_internal.api_key_use(@hash, @permission)",
                new { hash, permission },
                cancellationToken: cancellationToken
            )
        );
    }

    private sealed class Row
    {
        public Guid Id { get; init; }
        public string Name { get; init; } = "";
        public string Beginning { get; init; } = "";
        public Guid CreatedBy { get; init; }
        public string CreatedByName { get; init; } = "";
        public DateTime CreatedAt { get; init; }
        public DateTime ValidUntil { get; init; }
        public DateTime? LastUsedAt { get; init; }
        public string State { get; init; } = "";

        public ApiKeyResponse ToResponse() =>
            new(
                Id,
                Name,
                Beginning,
                CreatedBy,
                CreatedByName,
                CreatedAt,
                ValidUntil,
                LastUsedAt,
                Enum.Parse<ApiKeyState>(State, ignoreCase: true)
            );
    }
}

/// <summary>Which key a program has come with. Enough for a log, and nothing secret.</summary>
internal sealed record UsedApiKey(Guid Id, string Name);
