namespace Studio.Gateway.Tests.Accounts;

/// <summary>Two administrators at the same moment, and the last one.</summary>
public sealed class AccountRacesTests(TestDatabase database)
{
    /// <summary>Both have passed the first check, and then the first one takes the right away from the second.</summary>
    [Fact]
    public async Task ABlockedAdministratorWhoWaitsIsRefused()
    {
        var first = await database.AddPersonAsync(["admin"]);
        var second = await database.AddPersonAsync(["admin"]);
        await using var gateway = await database.OpenGatewayAsync(first);
        await using var waiting = await database.OpenGatewayAsync(second);
        string[] calls =
        [
            $"account_set_active('{first.Id}', {await gateway.VersionOfAsync(first.Id)}, false)",
            $"account_change('{first.Id}', {await gateway.VersionOfAsync(first.Id)}, 'x', 'X', array['sales'])",
            $"account_set_temporary_password('{first.Id}', {await gateway.VersionOfAsync(first.Id)}, 'h')",
            $"account_create('{Guid.NewGuid()}', 'X', array['admin'], 'h', null)",
        ];

        foreach (var call in calls)
        {
            var version = await gateway.VersionOfAsync(second.Id);
            await using var transaction = await gateway.BeginTransactionAsync(TestContext.Current.CancellationToken);
            await gateway.ExecuteAsync($"call auth_internal.account_set_active('{second.Id}', {version}, false)");
            var refused = waiting.AssertRefusedAsync("U1300", $"call auth_internal.{call}");
            await database.WaitUntilBlockedAsync(waiting);
            await transaction.CommitAsync(TestContext.Current.CancellationToken);
            await refused;

            version = await gateway.VersionOfAsync(second.Id);
            await gateway.ExecuteAsync($"call auth_internal.account_set_active('{second.Id}', {version}, true)");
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
            // Until the end nobody adds another administrator. The first lock is the one that changes of accounts take first.
            await admin.ExecuteAsync(
                """
                select pg_advisory_xact_lock(hashtext('studio.administrators'));
                lock table auth.user_roles in share row exclusive mode;
                """
            );
            await admin.ExecuteAsync($"delete from auth.user_roles where role = 'admin' and user_id <> '{last.Id}'");
            var call = change.Replace("{0}", await admin.VersionOfAsync(last.Id), StringComparison.Ordinal);
            await admin.AssertRefusedAsync("U1912", $"call auth_internal.{call}");
        }
    }
}
