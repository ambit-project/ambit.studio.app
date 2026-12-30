using Dapper;
using Npgsql;
using Studio.Shared.Database;

namespace Studio.Gateway.Features.Accounts;

/// <summary>The rules and the permission are in the procedures. A refusal comes as an exception and becomes an answer.</summary>
internal sealed class AccountStore(NpgsqlDataSource db)
{
    public Task<IReadOnlyList<AccountResponse>> ListAsync(Guid actor, CancellationToken cancellationToken) =>
        db.RunAsAsync<IReadOnlyList<AccountResponse>>(
            actor,
            async connection =>
                [
                    .. (
                        await connection.QueryAsync<Row>(
                            new CommandDefinition(
                                "select * from auth_internal.account_list()",
                                cancellationToken: cancellationToken
                            )
                        )
                    ).Select(row => row.ToResponse()),
                ],
            cancellationToken
        );

    public Task<Guid> CreateAsync(
        Guid actor,
        string login,
        string name,
        IReadOnlyList<AccountRole> roles,
        string passwordHash,
        CancellationToken cancellationToken
    ) =>
        db.RunAsAsync(
            actor,
            connection =>
                connection.ExecuteScalarAsync<Guid>(
                    new CommandDefinition(
                        "call auth_internal.account_create(@login, @name, @roles, @passwordHash, null)",
                        new
                        {
                            login,
                            name,
                            roles = CodesOf(roles),
                            passwordHash,
                        },
                        cancellationToken: cancellationToken
                    )
                ),
            cancellationToken
        );

    public Task ChangeAsync(
        Guid actor,
        Guid id,
        long rowVersion,
        string login,
        string name,
        IReadOnlyList<AccountRole> roles,
        CancellationToken cancellationToken
    ) =>
        CallAsync(
            actor,
            "call auth_internal.account_change(@id, @rowVersion, @login, @name, @roles)",
            new
            {
                id,
                rowVersion,
                login,
                name,
                roles = CodesOf(roles),
            },
            cancellationToken
        );

    public Task SetActiveAsync(
        Guid actor,
        Guid id,
        long rowVersion,
        bool isActive,
        CancellationToken cancellationToken
    ) =>
        CallAsync(
            actor,
            "call auth_internal.account_set_active(@id, @rowVersion, @isActive)",
            new
            {
                id,
                rowVersion,
                isActive,
            },
            cancellationToken
        );

    public Task SetTemporaryPasswordAsync(
        Guid actor,
        Guid id,
        long rowVersion,
        string passwordHash,
        CancellationToken cancellationToken
    ) =>
        CallAsync(
            actor,
            "call auth_internal.account_set_temporary_password(@id, @rowVersion, @passwordHash)",
            new
            {
                id,
                rowVersion,
                passwordHash,
            },
            cancellationToken
        );

    /// <summary>False when somebody already has an account.</summary>
    public async Task<bool> CreateFirstAsync(
        string login,
        string name,
        string passwordHash,
        CancellationToken cancellationToken
    )
    {
        await using var connection = await db.OpenConnectionAsync(cancellationToken);
        return await connection.ExecuteScalarAsync<bool>(
            new CommandDefinition(
                "call auth_internal.account_create_first(@id, @login, @name, @passwordHash, null)",
                new
                {
                    id = Guid.CreateVersion7(),
                    login,
                    name,
                    passwordHash,
                },
                cancellationToken: cancellationToken
            )
        );
    }

    private Task<int> CallAsync(Guid actor, string sql, object parameters, CancellationToken cancellationToken) =>
        db.RunAsAsync(
            actor,
            connection =>
                connection.ExecuteAsync(new CommandDefinition(sql, parameters, cancellationToken: cancellationToken)),
            cancellationToken
        );

    private static string[] CodesOf(IReadOnlyList<AccountRole> roles) => [.. roles.Select(role => role.Code)];

    private sealed class Row
    {
        public Guid Id { get; init; }
        public string Login { get; init; } = "";
        public string Name { get; init; } = "";
        public string[] Roles { get; init; } = [];
        public bool IsActive { get; init; }
        public bool MustChangePassword { get; init; }
        public DateTime? LastSignInAt { get; init; }
        public long RowVersion { get; init; }
        public Guid? Avatar { get; init; }

        public AccountResponse ToResponse() =>
            new(
                Id,
                Login,
                Name,
                [.. Roles.Select(AccountRoles.Parse)],
                IsActive,
                MustChangePassword,
                LastSignInAt,
                RowVersion,
                Avatar
            );
    }
}
