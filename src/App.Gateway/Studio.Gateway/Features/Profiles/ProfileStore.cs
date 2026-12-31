using Dapper;
using Npgsql;
using Studio.Gateway.Features.Accounts;
using Studio.Shared.Database;

namespace Studio.Gateway.Features.Profiles;

/// <summary>Whose profile the actor may see is decided in the database.</summary>
internal sealed class ProfileStore(NpgsqlDataSource db)
{
    public Task<ProfileResponse> FindAsync(
        Guid actor,
        Guid id,
        byte[] tokenHash,
        CancellationToken cancellationToken
    ) =>
        db.RunAsAsync(
            actor,
            async connection =>
            {
                var person = await connection.QuerySingleAsync<PersonRow>(
                    Command("select * from auth_internal.profile_find(@id)")
                );
                var sessions = await connection.QueryAsync<SessionRow>(
                    Command("select * from auth_internal.profile_sessions(@id, @tokenHash)")
                );
                var signIns = await connection.QueryAsync<SignInRow>(
                    Command("select * from auth_internal.profile_sign_ins(@id)")
                );
                var keys = await connection.QueryAsync<KeyRow>(
                    Command("select * from auth_internal.profile_keys(@id)")
                );
                return new ProfileResponse(
                    person.Id,
                    person.Login,
                    person.Name,
                    [.. person.Roles.Select(AccountRoles.Parse)],
                    person.Permissions,
                    person.IsActive,
                    person.CreatedAt,
                    person.Avatar,
                    [.. sessions.Select(row => row.ToResponse())],
                    [.. signIns.Select(row => row.ToResponse())],
                    [.. keys.Select(row => row.ToResponse())]
                );

                CommandDefinition Command(string sql) =>
                    new(sql, new { id, tokenHash }, cancellationToken: cancellationToken);
            },
            cancellationToken
        );

    public Task<Guid?> OwnAvatarAsync(Guid actor, CancellationToken cancellationToken) =>
        AskAsync<Guid?>(actor, "select auth_internal.own_avatar()", new { }, cancellationToken);

    /// <summary>Returns the key of the picture before, which nobody needs any more.</summary>
    public Task<Guid?> SetAvatarAsync(Guid actor, Guid key, CancellationToken cancellationToken) =>
        AskAsync<Guid?>(actor, "call auth_internal.own_avatar_set(@key, null)", new { key }, cancellationToken);

    /// <summary>Returns the key of the picture that nobody needs any more.</summary>
    public Task<Guid?> RemoveAvatarAsync(Guid actor, Guid id, CancellationToken cancellationToken) =>
        AskAsync<Guid?>(actor, "call auth_internal.avatar_remove(@id, null)", new { id }, cancellationToken);

    /// <summary>Without a session it ends all of them except the one that asks.</summary>
    public Task EndSessionsAsync(
        Guid actor,
        Guid id,
        Guid? session,
        byte[] tokenHash,
        CancellationToken cancellationToken
    ) =>
        AskAsync<object?>(
            actor,
            "call auth_internal.profile_sessions_end(@id, @session, @tokenHash)",
            new
            {
                id,
                session,
                tokenHash,
            },
            cancellationToken
        );

    private Task<T?> AskAsync<T>(Guid actor, string sql, object parameters, CancellationToken cancellationToken) =>
        db.RunAsAsync(
            actor,
            connection =>
                connection.ExecuteScalarAsync<T>(
                    new CommandDefinition(sql, parameters, cancellationToken: cancellationToken)
                ),
            cancellationToken
        );

    private sealed class PersonRow
    {
        public Guid Id { get; init; }
        public string Login { get; init; } = "";
        public string Name { get; init; } = "";
        public string[] Roles { get; init; } = [];
        public string[] Permissions { get; init; } = [];
        public bool IsActive { get; init; }
        public DateTime CreatedAt { get; init; }
        public Guid? Avatar { get; init; }
    }

    private sealed class SessionRow
    {
        public Guid Id { get; init; }
        public string? Address { get; init; }
        public string? Browser { get; init; }
        public DateTime CreatedAt { get; init; }
        public DateTime LastUsedAt { get; init; }
        public bool IsCurrent { get; init; }

        public SessionResponse ToResponse() => new(Id, Address, Browser, CreatedAt, LastUsedAt, IsCurrent);
    }

    private sealed class KeyRow
    {
        public Guid Id { get; init; }
        public string Name { get; init; } = "";
        public string Beginning { get; init; } = "";
        public bool IsReadOnly { get; init; }
        public DateTime CreatedAt { get; init; }
        public DateTime ValidUntil { get; init; }
        public DateTime? LastUsedAt { get; init; }

        public PersonalKeyResponse ToResponse() =>
            new(Id, Name, Beginning, IsReadOnly, CreatedAt, ValidUntil, LastUsedAt);
    }

    private sealed class SignInRow
    {
        public long Id { get; init; }
        public string? Address { get; init; }
        public string? Browser { get; init; }
        public bool Succeeded { get; init; }
        public DateTime AttemptedAt { get; init; }

        public SignInResponse ToResponse() => new(Id, Address, Browser, Succeeded, AttemptedAt);
    }
}
