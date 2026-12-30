namespace Studio.Gateway.Tests.Profiles;

/// <summary>What the database remembers about the place of a sign-in.</summary>
public sealed class SignInOriginTests(TestDatabase database)
{
    [Fact]
    public async Task AttemptsBelongToThePersonAndNotToTheLogin()
    {
        var anna = await database.AddPersonAsync(["sales"]);
        var piotr = await database.AddPersonAsync(["sales"]);
        await using var admin = await database.OpenAsync("postgres");
        await admin.ActAsAsync(anna.Id);
        await using var gateway = await database.OpenGatewayAsync(anna);
        await gateway.ExecuteAsync(
            $"call auth_internal.sign_in_failed(upper('{anna.Login}'), '203.0.113.7', repeat('b', 500))"
        );
        await gateway.ExecuteAsync("call auth_internal.sign_in_failed('nobody-has-it', '203.0.113.8', null)");

        await admin.ExecuteAsync($"update auth.users set login = 'old-{anna.Login}' where id = '{anna.Id}'");
        await admin.ExecuteAsync($"update auth.users set login = '{anna.Login}' where id = '{piotr.Id}'");

        Assert.Equal(
            "203.0.113.7 400 false",
            await gateway.OneAsync(
                $"""
                select concat_ws(' ', address, length(browser), succeeded::text)
                from auth_internal.profile_sign_ins('{anna.Id}')
                """
            )
        );
        await using var piotrs = await database.OpenGatewayAsync(piotr);
        Assert.Empty(await piotrs.RowsAsync($"select address from auth_internal.profile_sign_ins('{piotr.Id}')"));
    }

    [Theory]
    [InlineData("last_used_at = now() - interval '8 hours'")]
    [InlineData("created_at = now() - interval '7 days'")]
    [InlineData("ended_at = now()")]
    public async Task ASessionThatIsNotValidIsNotOnTheList(string change)
    {
        var anna = await database.AddPersonAsync(["sales"]);
        await using var admin = await database.OpenAsync("postgres");
        await using var gateway = await database.OpenGatewayAsync(anna);
        var list = $"select id::text from auth_internal.profile_sessions('{anna.Id}', null)";
        Assert.Single(await gateway.RowsAsync(list));

        await admin.ExecuteAsync($"update auth.sessions set {change} where user_id = '{anna.Id}'");

        Assert.Empty(await gateway.RowsAsync(list));
    }

    [Fact]
    public async Task ANewPictureDoesNotChangeTheVersionOfTheAccount()
    {
        var anna = await database.AddPersonAsync(["admin"]);
        await using var gateway = await database.OpenGatewayAsync(anna);
        var seen = await gateway.VersionOfAsync(anna.Id);

        await gateway.ExecuteAsync($"call auth_internal.own_avatar_set('{Guid.NewGuid()}', null)");

        Assert.Equal(seen, await gateway.VersionOfAsync(anna.Id));
    }

    /// <summary>Otherwise both would return the same old file, and the first of the new ones would stay for ever.</summary>
    [Fact]
    public async Task OfTwoPicturesAtOnceTheFirstIsReturnedToBeDeleted()
    {
        var anna = await database.AddPersonAsync(["sales"]);
        await using var first = await database.OpenGatewayAsync(anna);
        await using var second = await database.OpenGatewayAsync(anna);
        var key = Guid.NewGuid();
        await using var transaction = await first.BeginTransactionAsync(TestContext.Current.CancellationToken);
        await first.ExecuteAsync($"call auth_internal.own_avatar_set('{key}', null)");

        var waiting = second.CallAsync("auth_internal.own_avatar_set", ("file_key", Guid.NewGuid()), ("old_key", null));
        await database.WaitUntilBlockedAsync(second);
        await transaction.CommitAsync(TestContext.Current.CancellationToken);

        Assert.Equal(key, (await waiting)["p_old_key"]);
    }
}
