using Dapper;
using Npgsql;
using Studio.Shared.Database;

namespace Studio.Gateway.Features.PersonalKeys;

/// <summary>The rules are in the procedures. A refusal comes as an exception and becomes an answer.</summary>
internal sealed class PersonalKeyStore(NpgsqlDataSource db)
{
    public Task<Guid> CreateAsync(
        Guid actor,
        CreatePersonalKeyRequest request,
        byte[] hash,
        string beginning,
        CancellationToken cancellationToken
    ) =>
        db.RunAsAsync(
            actor,
            connection =>
                connection.ExecuteScalarAsync<Guid>(
                    new CommandDefinition(
                        "call auth_internal.own_key_create(@Name, @Days, @ReadOnly, @hash, @beginning, null)",
                        new
                        {
                            request.Name,
                            request.Days,
                            request.ReadOnly,
                            hash,
                            beginning,
                        },
                        cancellationToken: cancellationToken
                    )
                ),
            cancellationToken
        );

    public Task RevokeAsync(Guid actor, Guid person, Guid id, CancellationToken cancellationToken) =>
        db.RunAsAsync(
            actor,
            connection =>
                connection.ExecuteAsync(
                    new CommandDefinition(
                        "call auth_internal.profile_key_revoke(@person, @id)",
                        new { person, id },
                        cancellationToken: cancellationToken
                    )
                ),
            cancellationToken
        );

    /// <summary>False for every key that does not work, whatever the reason. Nobody is signed in here.</summary>
    public async Task<bool> UseAsync(byte[] hash, CancellationToken cancellationToken)
    {
        await using var connection = await db.OpenConnectionAsync(cancellationToken);
        return await connection.QuerySingleOrDefaultAsync<Guid?>(
            new CommandDefinition(
                "select id from auth_internal.personal_key_use(@hash)",
                new { hash },
                cancellationToken: cancellationToken
            )
        )
            is not null;
    }
}
