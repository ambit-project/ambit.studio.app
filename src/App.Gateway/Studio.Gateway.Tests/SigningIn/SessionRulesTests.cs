namespace Studio.Gateway.Tests.SigningIn;

/// <summary>What the database says about sessions and passwords.</summary>
public sealed class SessionRulesTests(TestDatabase database)
{
    [Fact]
    public async Task SigningInDoesNotChangeTheVersionOfTheAccount()
    {
        var admin = await database.AddPersonAsync(["admin"]);
        var anna = await database.AddPersonAsync(["sales"]);
        await using var gateway = await database.OpenGatewayAsync(admin);
        var seen = await gateway.VersionOfAsync(anna.Id);

        await gateway.ExecuteAsync($"call auth_internal.sign_in_failed('{anna.Login}', null, null)");
        await gateway.ExecuteAsync(
            $"call auth_internal.session_open('{anna.Id}', 'not a hash', sha256('{anna.Id}'), null, null, null)"
        );

        Assert.Equal(seen, await gateway.VersionOfAsync(anna.Id));
    }

    [Fact]
    public async Task APauseStopsAlsoAPasswordThatWasAlreadyCompared()
    {
        var anna = await database.AddPersonAsync(["sales"]);
        await using var admin = await database.OpenAsync("postgres");
        await using var gateway = await database.OpenGatewayAsync(anna);
        var hash = await admin.OneAsync($"select password_hash from auth.users where id = '{anna.Id}'");
        (string Name, object? Value)[] open =
        [
            ("user_id", anna.Id),
            ("password_hash", hash),
            ("token_hash", Guid.NewGuid().ToByteArray()),
            ("address", null),
            ("browser", null),
            ("opened", null),
        ];
        Assert.False(await ChangeAsync("not the hash"));
        for (var i = 0; i < 5; i++)
        {
            await gateway.ExecuteAsync($"call auth_internal.sign_in_failed('{anna.Login}', null, null)");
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

        Assert.Equal(valid ? 1 : 0, (await admin.PermissionsOfAsync(anna)).Count);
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
}
