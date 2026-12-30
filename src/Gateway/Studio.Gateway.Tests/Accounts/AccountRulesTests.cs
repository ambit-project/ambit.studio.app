using Npgsql;

namespace Studio.Gateway.Tests.Accounts;

/// <summary>Called as the gateway does it: with its role and the person who is signed in.</summary>
public sealed class AccountRulesTests(TestDatabase database)
{
    private async Task<NpgsqlConnection> GatewayAsync(Person person)
    {
        var gateway = await database.OpenAsync("studio_gateway");
        await gateway.ActAsAsync(person.Id);
        return gateway;
    }

    private static async Task<string> VersionOfAsync(NpgsqlConnection gateway, Guid id) =>
        Assert.Single(
            await gateway.RowsAsync($"select row_version::text from auth_internal.account_list() where id = '{id}'")
        );

    private static async Task<string> StateOfAsync(NpgsqlConnection gateway, Guid id) =>
        Assert.Single(
            await gateway.RowsAsync(
                $"""
                select concat_ws(' | ', login, name, roles, is_active, must_change_password)
                from auth_internal.account_list() where id = '{id}'
                """
            )
        );

    [Fact]
    public async Task OnlyWhoeverManagesAccountsMayUseThem()
    {
        var sales = await database.AddPersonAsync(["sales", "sales_manager", "delivery"]);
        await using var gateway = await GatewayAsync(sales);

        foreach (
            var call in (string[])
                [
                    "select from auth_internal.account_list()",
                    "call auth_internal.account_create('x', 'X', array['admin'], 'h', null)",
                    $"call auth_internal.account_change('{sales.Id}', 1, 'x', 'X', array['admin'])",
                    $"call auth_internal.account_set_active('{sales.Id}', 1, false)",
                    $"call auth_internal.account_set_temporary_password('{sales.Id}', 1, 'h')",
                ]
        )
        {
            await gateway.AssertRefusedAsync("U1300", call);
        }
    }

    [Fact]
    public async Task ATemporaryPasswordTakesAllPermissionsAway()
    {
        var admin = await database.AddPersonAsync(["admin"], mustChangePassword: true);
        await using var gateway = await GatewayAsync(admin);

        await gateway.AssertRefusedAsync("U1300", "select from auth_internal.account_list()");
        Assert.Equal(["{}"], await PermissionsAsync(gateway, admin));
    }

    [Fact]
    public async Task RulesOfAnAccountPointAtTheField()
    {
        var admin = await database.AddPersonAsync(["admin"]);
        await using var gateway = await GatewayAsync(admin);

        await RefusedAsync("U1010", "login", "'  ', 'X', array['sales']");
        await RefusedAsync("U1011", "login", "'a b', 'X', array['sales']");
        await RefusedAsync("U1011", "login", "'zz' || chr(160), 'X', array['sales']");
        await RefusedAsync("U1011", "login", "'żaba', 'X', array['sales']");
        await RefusedAsync("U1011", "login", "repeat('a', 101), 'X', array['sales']");
        await RefusedAsync("U1012", "name", "'free', null, array['sales']");
        await RefusedAsync("U1013", "name", "'free', repeat('a', 201), array['sales']");
        await RefusedAsync("U1014", "roles", "'free', 'X', array[]::text[]");
        await RefusedAsync("U1902", "login", $"upper('{admin.Login}'), 'X', array['sales']");

        Task RefusedAsync(string code, string column, string values) =>
            gateway.AssertRefusedAsync(code, $"call auth_internal.account_create({values}, 'h', null)", column);
    }

    [Fact]
    public async Task AChangeNeedsTheVersionThatWasSeen()
    {
        var admin = await database.AddPersonAsync(["admin"]);
        var anna = await database.AddPersonAsync(["sales"]);
        await using var gateway = await GatewayAsync(admin);
        var seen = await VersionOfAsync(gateway, anna.Id);
        var change =
            $"call auth_internal.account_change('{anna.Id}', {seen}, '{anna.Login}', 'Anna', array['delivery', 'sales'])";

        await gateway.ExecuteAsync(change);

        var changed = $"{anna.Login} | Anna | {{delivery,sales}} | t | f";
        Assert.Equal(changed, await StateOfAsync(gateway, anna.Id));
        await gateway.AssertRefusedAsync("U1901", change);
        await gateway.AssertRefusedAsync(
            "U1401",
            $"call auth_internal.account_set_active('{Guid.NewGuid()}', {seen}, false)"
        );
        Assert.Equal(changed, await StateOfAsync(gateway, anna.Id));
    }

    [Fact]
    public async Task ChangingNothingLeavesNoTrace()
    {
        var admin = await database.AddPersonAsync(["admin"]);
        var anna = await database.AddPersonAsync(["sales"]);
        await using var gateway = await GatewayAsync(admin);
        var seen = await VersionOfAsync(gateway, anna.Id);

        await gateway.ExecuteAsync(
            $"call auth_internal.account_change('{anna.Id}', {seen}, '{anna.Login}', 'Test Person', array['sales', 'sales'])"
        );

        Assert.Equal(seen, await VersionOfAsync(gateway, anna.Id));
    }

    [Fact]
    public async Task SigningInDoesNotChangeTheVersionOfTheAccount()
    {
        var admin = await database.AddPersonAsync(["admin"]);
        var anna = await database.AddPersonAsync(["sales"]);
        await using var gateway = await GatewayAsync(admin);
        var seen = await VersionOfAsync(gateway, anna.Id);

        await gateway.ExecuteAsync($"call auth_internal.sign_in_failed('{anna.Login}', null)");
        await gateway.ExecuteAsync(
            $"call auth_internal.session_open('{anna.Id}', 'not a hash', sha256('{anna.Id}'), null, null)"
        );

        Assert.Equal(seen, await VersionOfAsync(gateway, anna.Id));
    }

    [Fact]
    public async Task BlockingEndsSessions()
    {
        var admin = await database.AddPersonAsync(["admin"]);
        var anna = await database.AddPersonAsync(["sales"]);
        await using var gateway = await GatewayAsync(admin);
        Assert.Equal(["{companies.manage,crm.view,leads.manage}"], await PermissionsAsync(gateway, anna));

        await gateway.ExecuteAsync(
            $"call auth_internal.account_set_active('{anna.Id}', {await VersionOfAsync(gateway, anna.Id)}, false)"
        );
        Assert.Empty(await PermissionsAsync(gateway, anna));

        // Letting the person in again does not bring the old session back.
        await gateway.ExecuteAsync(
            $"call auth_internal.account_set_active('{anna.Id}', {await VersionOfAsync(gateway, anna.Id)}, true)"
        );
        Assert.Empty(await PermissionsAsync(gateway, anna));
    }

    /// <summary>Both have passed the first check, and then the first one takes the right away from the second.</summary>
    [Fact]
    public async Task ABlockedAdministratorWhoWaitsIsRefused()
    {
        var first = await database.AddPersonAsync(["admin"]);
        var second = await database.AddPersonAsync(["admin"]);
        await using var gateway = await GatewayAsync(first);
        await using var waiting = await GatewayAsync(second);
        string[] calls =
        [
            $"account_set_active('{first.Id}', {await VersionOfAsync(gateway, first.Id)}, false)",
            $"account_change('{first.Id}', {await VersionOfAsync(gateway, first.Id)}, 'x', 'X', array['sales'])",
            $"account_set_temporary_password('{first.Id}', {await VersionOfAsync(gateway, first.Id)}, 'h')",
            $"account_create('{Guid.NewGuid()}', 'X', array['admin'], 'h', null)",
        ];

        foreach (var call in calls)
        {
            var version = await VersionOfAsync(gateway, second.Id);
            await using var transaction = await gateway.BeginTransactionAsync(TestContext.Current.CancellationToken);
            await gateway.ExecuteAsync($"call auth_internal.account_set_active('{second.Id}', {version}, false)");
            var refused = waiting.AssertRefusedAsync("U1300", $"call auth_internal.{call}");
            await database.WaitUntilBlockedAsync(waiting);
            await transaction.CommitAsync(TestContext.Current.CancellationToken);
            await refused;

            version = await VersionOfAsync(gateway, second.Id);
            await gateway.ExecuteAsync($"call auth_internal.account_set_active('{second.Id}', {version}, true)");
        }
    }

    [Fact]
    public async Task APauseStopsAlsoAPasswordThatWasAlreadyCompared()
    {
        var anna = await database.AddPersonAsync(["sales"]);
        await using var admin = await database.OpenAsync("postgres");
        await using var gateway = await GatewayAsync(anna);
        var hash = await admin.OneAsync($"select password_hash from auth.users where id = '{anna.Id}'");
        (string Name, object? Value)[] open =
        [
            ("user_id", anna.Id),
            ("password_hash", hash),
            ("token_hash", Guid.NewGuid().ToByteArray()),
            ("address", null),
            ("opened", null),
        ];
        Assert.False(await ChangeAsync("not the hash"));
        for (var i = 0; i < 5; i++)
        {
            await gateway.ExecuteAsync($"call auth_internal.sign_in_failed('{anna.Login}', null)");
        }

        Assert.False(await ChangeAsync(hash));
        Assert.Equal(false, (await gateway.CallAsync("auth_internal.session_open", open))["p_opened"]);
        await admin.ExecuteAsync($"delete from auth.sign_in_attempts where login = '{anna.Login}'");
        Assert.True(await ChangeAsync(hash));

        async Task<bool> ChangeAsync(string old) =>
            (bool)
                (
                    await gateway.CallAsync(
                        "auth_internal.own_password_change",
                        ("old_hash", old),
                        ("new_hash", "new"),
                        ("token_hash", anna.TokenHash),
                        ("changed", null)
                    )
                )["p_changed"]!;
    }

    [Fact]
    public async Task ATemporaryPasswordEndsSessionsAndHasToBeChanged()
    {
        var admin = await database.AddPersonAsync(["admin"]);
        var anna = await database.AddPersonAsync(["sales"]);
        await using var gateway = await GatewayAsync(admin);

        await gateway.ExecuteAsync(
            $"call auth_internal.account_set_temporary_password('{anna.Id}', {await VersionOfAsync(gateway, anna.Id)}, 'h')"
        );

        Assert.Empty(await PermissionsAsync(gateway, anna));
        Assert.EndsWith("| t | t", await StateOfAsync(gateway, anna.Id), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("8 hours", "0 days", false)]
    [InlineData("7 hours 59 minutes", "0 days", true)]
    [InlineData("0 hours", "7 days", false)]
    [InlineData("0 hours", "6 days 23 hours", true)]
    public async Task ASessionExpires(string unused, string age, bool valid)
    {
        var anna = await database.AddPersonAsync(["sales"]);
        await using var admin = await database.OpenAsync("postgres");
        await admin.ExecuteAsync(
            $"""
            update auth.sessions set last_used_at = now() - interval '{unused}', created_at = now() - interval '{age}'
            where user_id = '{anna.Id}'
            """
        );

        Assert.Equal(valid ? 1 : 0, (await PermissionsAsync(admin, anna)).Count);
    }

    [Fact]
    public async Task UseProlongsASessionAtMostOnceAMinute()
    {
        var anna = await database.AddPersonAsync(["sales"]);
        await using var admin = await database.OpenAsync("postgres");

        Assert.Equal("00:00:30", await AfterUseAsync("30 seconds"));
        Assert.Equal("00:00:00", await AfterUseAsync("2 minutes"));

        async Task<string> AfterUseAsync(string unused)
        {
            // In one transaction, so now() stands still.
            await using var transaction = await admin.BeginTransactionAsync(TestContext.Current.CancellationToken);
            await admin.ExecuteAsync(
                $"update auth.sessions set last_used_at = now() - interval '{unused}' where user_id = '{anna.Id}'"
            );
            await admin.ExecuteAsync(
                $"select from auth_internal.session_use('\\x{Convert.ToHexString(anna.TokenHash)}')"
            );
            return Assert.Single(
                await admin.RowsAsync(
                    $"select (now() - last_used_at)::text from auth.sessions where user_id = '{anna.Id}'"
                )
            );
        }
    }

    /// <summary>In transactions that never commit, because other tests need administrators too.</summary>
    [Fact]
    public async Task TheLastAdministratorStays()
    {
        var last = await database.AddPersonAsync(["admin"]);
        await using var admin = await database.OpenAsync("postgres");
        await admin.ActAsAsync(last.Id);

        foreach (
            var change in (string[])
                [
                    $"account_change('{last.Id}', {{0}}, '{last.Login}', 'X', array['sales'])",
                    $"account_set_active('{last.Id}', {{0}}, false)",
                ]
        )
        {
            await using var transaction = await admin.BeginTransactionAsync(TestContext.Current.CancellationToken);
            await admin.ExecuteAsync($"delete from auth.user_roles where role = 'admin' and user_id <> '{last.Id}'");
            var call = change.Replace("{0}", await VersionOfAsync(admin, last.Id), StringComparison.Ordinal);
            await admin.AssertRefusedAsync("U1912", $"call auth_internal.{call}");
        }
    }

    private static Task<List<string>> PermissionsAsync(NpgsqlConnection connection, Person person) =>
        connection.RowsAsync(
            $"select permissions::text from auth_internal.session_find('\\x{Convert.ToHexString(person.TokenHash)}')"
        );
}
