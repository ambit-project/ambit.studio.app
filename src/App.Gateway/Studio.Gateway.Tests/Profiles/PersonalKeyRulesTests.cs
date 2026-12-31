using Npgsql;

namespace Studio.Gateway.Tests.Profiles;

/// <summary>What the database says about keys of people.</summary>
public sealed class PersonalKeyRulesTests(TestDatabase database) : IAsyncLifetime
{
    private const string Create = "call auth_internal.own_key_create(@name, @days, false, @hash, 'pat_AbCd', null)";
    private const string Keys = "select name from auth_internal.profile_keys(@id)";
    private const string Revoke = "call auth_internal.profile_key_revoke(@person, @id)";

    private Person _anna = null!;
    private NpgsqlConnection _gateway = null!;

    public async ValueTask InitializeAsync()
    {
        _anna = await database.AddPersonAsync(["sales"]);
        _gateway = await database.OpenGatewayAsync(_anna);
    }

    public ValueTask DisposeAsync() => _gateway.DisposeAsync();

    [Theory]
    [InlineData(null, 30, "U1015", "name")]
    [InlineData("  ", 30, "U1015", "name")]
    [InlineData("A", null, "U1016", "days")]
    [InlineData("A", 31, "U1016", "days")]
    public async Task ARefusalPointsAtTheField(string? name, int? days, string code, string column) =>
        await _gateway.AssertRefusedAsync(code, Create, New(name, days), column);

    [Fact]
    public async Task TheEleventhKeyIsRefusedAndOnlyOwnKeysThatWorkCount()
    {
        await database.AddPersonalKeyAsync(_anna, days: -1);
        await database.AddPersonalKeyAsync(await database.AddPersonAsync(["sales"]));
        for (var i = 0; i < 10; i++)
        {
            await _gateway.ExecuteAsync(Create, New($"Key {i}", 30));
        }

        await _gateway.AssertRefusedAsync("U1916", Create, New("One too many", 30));
    }

    [Fact]
    public async Task AKeyIsThePersonForAServiceAndNotForABrowser()
    {
        var key = await database.AddPersonalKeyAsync(_anna, readOnly: true);

        Assert.Equal([$"{_anna.Id} true true"], await FindAsync(key.Hash));
        Assert.Equal([$"{_anna.Id} false false"], await FindAsync(_anna.TokenHash));
        Assert.Empty(
            await _gateway.RowsAsync<Guid>(
                "select user_id from auth_internal.session_use(@hash)",
                new { hash = key.Hash }
            )
        );
    }

    [Theory]
    [InlineData("update auth.personal_keys set revoked_at = now() where user_id = @anna")]
    [InlineData("update auth.personal_keys set valid_until = now() where user_id = @anna")]
    [InlineData("update auth.users set is_active = false where id = @anna")]
    public async Task WhatEndsAKeyEndsItAtOnce(string change)
    {
        var key = await database.AddPersonalKeyAsync(_anna);
        Assert.Single(await UseAsync(key));

        await ChangeAsync(change);

        Assert.Empty(await UseAsync(key));
        Assert.Empty(await FindAsync(key.Hash));
    }

    [Fact]
    public async Task ATemporaryPasswordStopsTheKeysUntilItIsChanged()
    {
        var key = await database.AddPersonalKeyAsync(_anna);
        await ChangeAsync("update auth.users set must_change_password = true where id = @anna");

        Assert.Empty(await UseAsync(key));
        await _gateway.AssertRefusedAsync("U1300", Create, New("A", 30));
        await _gateway.AssertRefusedAsync("U1300", Keys, new { id = _anna.Id });
    }

    [Fact]
    public async Task OnlyThePersonAndWhoeverManagesAccountsSeeAndRevokeAKey()
    {
        var key = await database.AddPersonalKeyAsync(_anna);
        var bruno = await database.AddPersonAsync(["sales_manager"]);
        await using var other = await database.OpenGatewayAsync(bruno);
        await using var admin = await database.OpenGatewayAsync(await database.AddPersonAsync(["admin"]));

        await other.AssertRefusedAsync("U1300", Keys, new { id = _anna.Id });
        await other.AssertRefusedAsync("U1300", Revoke, new { person = _anna.Id, id = key.Id });
        // Saying that the key is their own does not help.
        await other.AssertRefusedAsync("U1408", Revoke, new { person = bruno.Id, id = key.Id });
        Assert.Equal(["Claude"], await admin.RowsAsync<string>(Keys, new { id = _anna.Id }));
        await admin.ExecuteAsync(Revoke, new { person = _anna.Id, id = key.Id });
        await _gateway.AssertRefusedAsync("U1917", Revoke, new { person = _anna.Id, id = key.Id });
        Assert.Empty(await _gateway.RowsAsync<string>(Keys, new { id = _anna.Id }));
    }

    [Fact]
    public async Task TheHistoryHasTheKeyWithoutItsHash()
    {
        await _gateway.ExecuteAsync(Create, New("Laptop", 30));

        await using var admin = await database.OpenAsync("postgres");
        var entry = await admin.OneAsync<string>(
            "select after::text from audit.change_log where table_name = 'personal_keys' and actor_id = @anna",
            new { anna = _anna.Id }
        );
        Assert.Contains("Laptop", entry, StringComparison.Ordinal);
        Assert.DoesNotContain("hash", entry, StringComparison.Ordinal);
    }

    private static object New(string? name, int? days) =>
        new
        {
            name,
            days,
            hash = TestKey.HashOf(PersonalKeys.NewText()),
        };

    private Task<List<Guid>> UseAsync(TestKey key) =>
        _gateway.RowsAsync<Guid>("select user_id from auth_internal.personal_key_use(@hash)", new { hash = key.Hash });

    private Task<List<string>> FindAsync(byte[] hash) =>
        _gateway.RowsAsync<string>(
            "select concat_ws(' ', user_id, is_agent::text, is_read_only::text) from auth_internal.session_find(@hash)",
            new { hash }
        );

    private async Task ChangeAsync(string sql)
    {
        await using var admin = await database.OpenAsync("postgres");
        await admin.ActAsAsync(_anna.Id);
        await admin.ExecuteAsync(sql, new { anna = _anna.Id });
    }
}
