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

        await gateway.ExecuteAsync("call auth_internal.sign_in_failed(@login, null, null)", new { login = anna.Login });
        await gateway.ExecuteAsync(
            "call auth_internal.session_open(@anna, 'not a hash', sha256(@anna::text::bytea), null, null, null)",
            new { anna = anna.Id }
        );

        Assert.Equal(seen, await gateway.VersionOfAsync(anna.Id));
    }

    [Fact]
    public async Task APauseStopsAlsoAPasswordThatWasAlreadyCompared()
    {
        var anna = await database.AddPersonAsync(["sales"]);
        await using var admin = await database.OpenAsync("postgres");
        await using var gateway = await database.OpenGatewayAsync(anna);
        var hash = await admin.OneAsync<string>(
            "select password_hash from auth.users where id = @anna",
            new { anna = anna.Id }
        );

        Assert.False(await ChangeAsync("not the hash"));
        for (var i = 0; i < 5; i++)
        {
            await gateway.ExecuteAsync(
                "call auth_internal.sign_in_failed(@login, null, null)",
                new { login = anna.Login }
            );
        }

        Assert.False(await ChangeAsync(hash));
        var session = await gateway.CallAsync(
            "auth_internal.session_open",
            new Dictionary<string, object?>
            {
                ["user_id"] = anna.Id,
                ["password_hash"] = hash,
                ["token_hash"] = Guid.NewGuid().ToByteArray(),
                ["address"] = null,
                ["browser"] = null,
            },
            "opened"
        );
        Assert.False(session.Get<bool>("opened"));
        await admin.ExecuteAsync("delete from auth.sign_in_attempts where login = @login", new { login = anna.Login });
        Assert.True(await ChangeAsync(hash));

        async Task<bool> ChangeAsync(string old)
        {
            var answer = await gateway.CallAsync(
                "auth_internal.own_password_change",
                new
                {
                    old_hash = old,
                    new_hash = "new",
                    token_hash = anna.TokenHash,
                },
                "changed"
            );
            return answer.Get<bool>("changed");
        }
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
            """
            update auth.sessions set last_used_at = now() - @unused::interval, created_at = now() - @age::interval
            where user_id = @anna
            """,
            new
            {
                unused,
                age,
                anna = anna.Id,
            }
        );

        Assert.Equal(valid ? 1 : 0, (await admin.PermissionsOfAsync(anna)).Count);
    }

    [Fact]
    public async Task UseProlongsASessionAtMostOnceAMinute()
    {
        var anna = await database.AddPersonAsync(["sales"]);
        await using var admin = await database.OpenAsync("postgres");

        Assert.Equal(TimeSpan.FromSeconds(30), await AfterUseAsync("30 seconds"));
        Assert.Equal(TimeSpan.Zero, await AfterUseAsync("2 minutes"));

        async Task<TimeSpan> AfterUseAsync(string unused)
        {
            // In one transaction, so now() stands still.
            await using var transaction = await admin.BeginTransactionAsync(TestContext.Current.CancellationToken);
            await admin.ExecuteAsync(
                "update auth.sessions set last_used_at = now() - @unused::interval where user_id = @anna",
                new { unused, anna = anna.Id }
            );
            await admin.ExecuteAsync("select from auth_internal.session_use(@token)", new { token = anna.TokenHash });
            return await admin.OneAsync<TimeSpan>(
                "select now() - last_used_at from auth.sessions where user_id = @anna",
                new { anna = anna.Id }
            );
        }
    }
}
