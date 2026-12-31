using Npgsql;

namespace Studio.Gateway.Tests.ApiKeys;

/// <summary>What the database says about keys.</summary>
[Collection(KeysOneByOne.Name)]
public sealed class ApiKeyRulesTests(TestDatabase database) : IAsyncLifetime
{
    private const string Create = "call auth_internal.api_key_create(@name, @days, @hash, 'sk_AbCd', null)";
    private const string Use = "select name from auth_internal.api_key_use(@hash, 'contract.reload')";
    private const string States = "select state from auth_internal.api_key_list() order by state";

    private Person _adam = null!;
    private NpgsqlConnection _gateway = null!;

    public async ValueTask InitializeAsync()
    {
        await database.ForgetKeysAsync();
        _adam = await database.AddPersonAsync(["admin"]);
        _gateway = await database.OpenGatewayAsync(_adam);
    }

    public ValueTask DisposeAsync() => _gateway.DisposeAsync();

    [Theory]
    [InlineData("sales")]
    [InlineData("sales_manager")]
    [InlineData("delivery")]
    [InlineData("accountant")]
    [InlineData("marketing")]
    public async Task OnlyWhoeverManagesKeysMayUseTheProcedures(string role)
    {
        var key = await database.AddKeyAsync(_adam);
        await using var other = await database.OpenGatewayAsync(await database.AddPersonAsync([role]));

        await other.AssertRefusedAsync("U1300", "select from auth_internal.api_key_list()");
        await other.AssertRefusedAsync("U1300", Create, New("A", 30));
        await other.AssertRefusedAsync("U1300", "call auth_internal.api_key_revoke(@id)", new { id = key.Id });
        Assert.Equal(["Pipeline"], await _gateway.RowsAsync<string>(Use, new { hash = key.Hash }));
    }

    [Theory]
    [InlineData(null, 30, "U1015", "name")]
    [InlineData("  ", 30, "U1015", "name")]
    [InlineData("A", null, "U1016", "days")]
    [InlineData("A", 0, "U1016", "days")]
    [InlineData("A", 31, "U1016", "days")]
    [InlineData("A", 366, "U1016", "days")]
    [InlineData("A", -30, "U1016", "days")]
    public async Task ARefusalPointsAtTheField(string? name, int? days, string code, string column) =>
        await _gateway.AssertRefusedAsync(code, Create, New(name, days), column);

    [Fact]
    public async Task ANameHasAtMostAHundredCharacters()
    {
        await _gateway.ExecuteAsync(Create, New($" {new string('a', 100)} ", 90));
        await _gateway.AssertRefusedAsync("U1015", Create, New(new string('a', 101), 90), "name");
    }

    [Theory]
    [InlineData(30)]
    [InlineData(90)]
    [InlineData(365)]
    public async Task AKeyEndsAfterItsDays(int days)
    {
        await _gateway.ExecuteAsync(Create, New("A", days));

        Assert.Equal(
            days,
            await _gateway.OneAsync<int>(
                "select extract(day from valid_until - created_at)::int from auth_internal.api_key_list()"
            )
        );
    }

    [Fact]
    public async Task TheEleventhKeyIsRefusedAndOldOnesDoNotCount()
    {
        await database.AddKeyAsync(_adam, days: -1);
        var revoked = await database.AddKeyAsync(_adam);
        await _gateway.ExecuteAsync("call auth_internal.api_key_revoke(@id)", new { id = revoked.Id });
        for (var i = 0; i < 10; i++)
        {
            await _gateway.ExecuteAsync(Create, New($"Key {i}", 30));
        }

        await _gateway.AssertRefusedAsync("U1916", Create, New("One too many", 30));
    }

    [Fact]
    public async Task TwoAtOnceDoNotGetPastTheLimit()
    {
        for (var i = 0; i < 9; i++)
        {
            await database.AddKeyAsync(_adam);
        }
        await using var other = await database.OpenGatewayAsync(await database.AddPersonAsync(["admin"]));

        await using var transaction = await _gateway.BeginTransactionAsync(TestContext.Current.CancellationToken);
        await _gateway.ExecuteAsync(Create, New("The tenth", 30));
        var refused = other.AssertRefusedAsync("U1916", Create, New("The eleventh", 30));
        await database.WaitUntilBlockedAsync(other);
        await transaction.CommitAsync(TestContext.Current.CancellationToken);

        await refused;
    }

    [Fact]
    public async Task AKeyIsRevokedOnceAndForGood()
    {
        var key = await database.AddKeyAsync(_adam);
        var revoke = "call auth_internal.api_key_revoke(@id)";

        await _gateway.ExecuteAsync(revoke, new { id = key.Id });

        Assert.Empty(await _gateway.RowsAsync<string>(Use, new { hash = key.Hash }));
        Assert.Equal(["revoked"], await _gateway.RowsAsync<string>(States));
        await _gateway.AssertRefusedAsync("U1917", revoke, new { id = key.Id });
        await _gateway.AssertRefusedAsync("U1408", revoke, new { id = Guid.NewGuid() });
    }

    [Fact]
    public async Task AKeyWorksOnlyForWhatItWasMadeAndUntilItsEnd()
    {
        var key = await database.AddKeyAsync(_adam);
        var old = await database.AddKeyAsync(_adam, days: -1);
        // Nobody is signed in when a program comes.
        await using var gateway = await database.OpenAsync("app");

        Assert.Equal(["Pipeline"], await gateway.RowsAsync<string>(Use, new { hash = key.Hash }));
        Assert.Empty(await gateway.RowsAsync<string>(Use, new { hash = old.Hash }));
        Assert.Empty(await gateway.RowsAsync<string>(Use, new { hash = TestKey.HashOf("another") }));
        Assert.Empty(
            await gateway.RowsAsync<string>(
                "select name from auth_internal.api_key_use(@hash, 'accounts.manage')",
                new { hash = key.Hash }
            )
        );
        Assert.Equal(
            ["active used", "expired"],
            await _gateway.RowsAsync<string>(
                """
                select concat_ws(' ', state, case when last_used_at is not null then 'used' end)
                from auth_internal.api_key_list() order by 1
                """
            )
        );
    }

    [Theory]
    [InlineData("update auth.users set is_active = false where id = @id")]
    [InlineData("update auth.users set must_change_password = true where id = @id")]
    [InlineData("update auth.user_roles set role = 'sales' where user_id = @id")]
    public async Task AKeyStopsWithThePersonWhoMadeIt(string change)
    {
        var creator = await database.AddPersonAsync(["admin"]);
        var key = await database.AddKeyAsync(creator);
        Assert.Single(await _gateway.RowsAsync<string>(Use, new { hash = key.Hash }));

        await using var admin = await database.OpenAsync("postgres");
        await admin.ActAsAsync(_adam.Id);
        await admin.ExecuteAsync(change, new { id = creator.Id });

        Assert.Empty(await _gateway.RowsAsync<string>(Use, new { hash = key.Hash }));
        Assert.Equal(["blocked"], await _gateway.RowsAsync<string>(States));
    }

    [Fact]
    public async Task TheHistoryKnowsNeitherTheHashNorTheUse()
    {
        await _gateway.ExecuteAsync(Create, New("Pipeline", 30));
        var id = await _gateway.OneAsync<Guid>("select id from auth_internal.api_key_list()");
        await _gateway.ExecuteAsync("call auth_internal.api_key_revoke(@id)", new { id });

        Assert.Equal(
            ["added: beginning, name, permission, revoked_at, valid_until", "changed: revoked_at"],
            await _gateway.RowsAsync<string>(
                """
                select kind || ': ' || (select string_agg(key, ', ' order by key) from jsonb_object_keys(after) as key)
                from audit_app.changes where row_id = @id and actor_id = @adam order by id
                """,
                new { id, adam = _adam.Id }
            )
        );
    }

    private static object New(string? name, int? days) =>
        new
        {
            name,
            days,
            hash = TestKey.HashOf(TestKey.NewText()),
        };
}
