namespace Studio.Gateway.Tests.Accounts;

/// <summary>What the database says about accounts.</summary>
public sealed class AccountRulesTests(TestDatabase database)
{
    [Fact]
    public async Task OnlyWhoeverManagesAccountsMayUseThem()
    {
        var sales = await database.AddPersonAsync(["sales", "sales_manager", "delivery"]);
        await using var gateway = await database.OpenGatewayAsync(sales);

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
        await using var gateway = await database.OpenGatewayAsync(admin);

        await gateway.AssertRefusedAsync("U1300", "select from auth_internal.account_list()");
        Assert.Equal(["{}"], await gateway.PermissionsOfAsync(admin));
    }

    [Fact]
    public async Task RulesOfAnAccountPointAtTheField()
    {
        var admin = await database.AddPersonAsync(["admin"]);
        await using var gateway = await database.OpenGatewayAsync(admin);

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
        await using var gateway = await database.OpenGatewayAsync(admin);
        var seen = await gateway.VersionOfAsync(anna.Id);
        var change =
            $"call auth_internal.account_change('{anna.Id}', {seen}, '{anna.Login}', 'Anna', array['delivery', 'sales'])";

        await gateway.ExecuteAsync(change);

        var changed = $"{anna.Login} | Anna | {{delivery,sales}} | t | f";
        Assert.Equal(changed, await gateway.StateOfAsync(anna.Id));
        await gateway.AssertRefusedAsync("U1901", change);
        await gateway.AssertRefusedAsync(
            "U1401",
            $"call auth_internal.account_set_active('{Guid.NewGuid()}', {seen}, false)"
        );
        Assert.Equal(changed, await gateway.StateOfAsync(anna.Id));
    }

    [Fact]
    public async Task ChangingNothingLeavesNoTrace()
    {
        var admin = await database.AddPersonAsync(["admin"]);
        var anna = await database.AddPersonAsync(["sales"]);
        await using var gateway = await database.OpenGatewayAsync(admin);
        var seen = await gateway.VersionOfAsync(anna.Id);

        await gateway.ExecuteAsync(
            $"call auth_internal.account_change('{anna.Id}', {seen}, '{anna.Login}', 'Test Person', array['sales', 'sales'])"
        );

        Assert.Equal(seen, await gateway.VersionOfAsync(anna.Id));
    }

    [Fact]
    public async Task BlockingEndsSessions()
    {
        var admin = await database.AddPersonAsync(["admin"]);
        var anna = await database.AddPersonAsync(["sales"]);
        await using var gateway = await database.OpenGatewayAsync(admin);
        Assert.Equal(
            ["{companies.manage,crm.view,leads.manage,marketing.order,marketing.view}"],
            await gateway.PermissionsOfAsync(anna)
        );

        await gateway.ExecuteAsync(
            $"call auth_internal.account_set_active('{anna.Id}', {await gateway.VersionOfAsync(anna.Id)}, false)"
        );
        Assert.Empty(await gateway.PermissionsOfAsync(anna));

        // Letting the person in again does not bring the old session back.
        await gateway.ExecuteAsync(
            $"call auth_internal.account_set_active('{anna.Id}', {await gateway.VersionOfAsync(anna.Id)}, true)"
        );
        Assert.Empty(await gateway.PermissionsOfAsync(anna));
    }

    [Fact]
    public async Task ATemporaryPasswordEndsSessionsAndHasToBeChanged()
    {
        var admin = await database.AddPersonAsync(["admin"]);
        var anna = await database.AddPersonAsync(["sales"]);
        await using var gateway = await database.OpenGatewayAsync(admin);

        await gateway.ExecuteAsync(
            $"call auth_internal.account_set_temporary_password('{anna.Id}', {await gateway.VersionOfAsync(anna.Id)}, 'h')"
        );

        Assert.Empty(await gateway.PermissionsOfAsync(anna));
        Assert.EndsWith("| t | t", await gateway.StateOfAsync(anna.Id), StringComparison.Ordinal);
    }
}
