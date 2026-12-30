using Dapper;
using Npgsql;
using Studio.Gateway.Sessions;
using Studio.Shared.Database;

namespace Studio.Gateway.Features.SigningIn;

internal sealed class SignInCandidate
{
    public Guid UserId { get; init; }
    public string PasswordHash { get; init; } = "";
}

/// <summary>Works mostly before anybody is signed in, so without an actor. Each call commits at once.</summary>
internal sealed class SignInStore(NpgsqlDataSource db)
{
    /// <summary>Null for an unknown or blocked person and during a pause.</summary>
    public async Task<SignInCandidate?> FindAsync(string login, CancellationToken cancellationToken)
    {
        await using var connection = await db.OpenConnectionAsync(cancellationToken);
        return await connection.QuerySingleOrDefaultAsync<SignInCandidate>(
            new CommandDefinition(
                "select user_id, password_hash from auth_internal.sign_in_find(@login)",
                new { login },
                cancellationToken: cancellationToken
            )
        );
    }

    /// <summary>Counted also when the caller has already gone, so without a token.</summary>
    public async Task FailedAsync(string login, BrowserOrigin origin)
    {
        await using var connection = await db.OpenConnectionAsync();
        await connection.ExecuteAsync(
            "call auth_internal.sign_in_failed(@login, @address::inet, @Browser)",
            new
            {
                login,
                address = origin.Address?.ToString(),
                origin.Browser,
            }
        );
    }

    /// <summary>False when the account has changed since the candidate was found.</summary>
    public async Task<bool> OpenAsync(
        SignInCandidate candidate,
        byte[] tokenHash,
        BrowserOrigin origin,
        CancellationToken cancellationToken
    )
    {
        await using var connection = await db.OpenConnectionAsync(cancellationToken);
        return await connection.ExecuteScalarAsync<bool>(
            new CommandDefinition(
                "call auth_internal.session_open(@UserId, @PasswordHash, @tokenHash, @address::inet, @Browser, null)",
                new
                {
                    candidate.UserId,
                    candidate.PasswordHash,
                    tokenHash,
                    address = origin.Address?.ToString(),
                    origin.Browser,
                },
                cancellationToken: cancellationToken
            )
        );
    }

    public async Task EndAsync(byte[] tokenHash)
    {
        await using var connection = await db.OpenConnectionAsync();
        await connection.ExecuteAsync("call auth_internal.session_end(@tokenHash)", new { tokenHash });
    }

    /// <summary>The session with this token stays, the others end. False when the old password is not valid any more.</summary>
    public Task<bool> ChangeOwnPasswordAsync(
        Guid actor,
        string oldHash,
        string newHash,
        byte[] tokenHash,
        CancellationToken cancellationToken
    ) =>
        db.RunAsAsync(
            actor,
            connection =>
                connection.ExecuteScalarAsync<bool>(
                    new CommandDefinition(
                        "call auth_internal.own_password_change(@oldHash, @newHash, @tokenHash, null)",
                        new
                        {
                            oldHash,
                            newHash,
                            tokenHash,
                        },
                        cancellationToken: cancellationToken
                    )
                ),
            cancellationToken
        );
}
