using System.Diagnostics;
using System.Net;
using System.Text.Json;

namespace Studio.SystemTests;

/// <summary>
/// Apart from all other tests: a view with a wrong type would stop every gateway that starts at that moment. The worker does
/// not run here, so each reload has one service that fails.
/// </summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class Alone
{
    public const string Name = "Alone";
}

[Collection(Alone.Name)]
public sealed class ContractReloadTests(TestDatabase database) : IAsyncLifetime
{
    private const string Reload = "/api/admin/contract-reload";

    private readonly StudioSystem _system = new(database);

    public async ValueTask InitializeAsync()
    {
        await database.ForgetKeysAsync();
        await RunAsync("drop view if exists marketing_app.fresh, marketing_app.broken, crm_app.broken");
    }

    public ValueTask DisposeAsync() => _system.DisposeAsync();

    [Fact]
    public async Task ANewViewWorksWithoutARestart()
    {
        var key = await AddKeyAsync();
        var browser = await _system.SignInAsync(await _system.AddPersonAsync("marketing"));
        Assert.Equal(HttpStatusCode.NotFound, await browser.StatusOfAsync("/api/marketing/fresh"));
        await RunAsync("create view marketing_app.fresh as select 1 as one");

        var (status, body) = await ReloadAsync(_system, key);

        // Only the worker is missing.
        Assert.Equal((502, "gateway crm delivery billing -jobs mcp"), (status, Summary(body)));
        Assert.Equal(HttpStatusCode.OK, await browser.StatusOfAsync("/api/marketing/fresh"));
        var gateway = body[0];
        Assert.Matches("^[0-9a-f]{16}$", gateway.GetProperty("fingerprint").GetString());
        Assert.True(gateway.GetProperty("objects").GetInt32() > 0);
        // Where the services are is nobody's business.
        Assert.DoesNotContain("http", body.ToString(), StringComparison.OrdinalIgnoreCase);
        Assert.Contains(_system.Log, line => line.Contains($"The key Pipeline ({key.Id})", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("marketing_app", "-gateway crm delivery billing -jobs mcp", "/api/marketing/requests")]
    [InlineData("crm_app", "gateway -crm delivery billing -jobs mcp", "/api/crm/companies")]
    public async Task AWrongContractIsDescribedAndTheOldOneStays(string schema, string expected, string old)
    {
        var key = await AddKeyAsync();
        var browser = await _system.SignInAsync(await _system.AddPersonAsync("sales_manager"));
        Assert.Equal(HttpStatusCode.OK, await browser.StatusOfAsync(old));
        await RunAsync($"create view {schema}.broken as select 1.5::float8 as x");
        try
        {
            var (status, body) = await ReloadAsync(_system, key);

            Assert.Equal((502, expected), (status, Summary(body)));
            Assert.Contains($"{schema}.broken", body.ToString(), StringComparison.Ordinal);
            Assert.Equal(HttpStatusCode.OK, await browser.StatusOfAsync(old));
        }
        finally
        {
            await RunAsync($"drop view {schema}.broken");
        }
    }

    [Fact]
    public async Task AServiceThatDoesNotAnswerDoesNotStopTheOthers()
    {
        await using var system = new StudioSystem(database, silent: "billing");
        var key = await AddKeyAsync();
        var watch = Stopwatch.StartNew();

        var (status, body) = await ReloadAsync(system, key);

        Assert.Equal((502, "gateway crm delivery -billing -jobs -mcp"), (status, Summary(body)));
        Assert.InRange(watch.Elapsed, TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(10));
    }

    [Fact]
    public async Task OnlyOneReloadRunsAtATime()
    {
        await using var system = new StudioSystem(database, silent: "billing");
        var key = await AddKeyAsync();

        var answers = await Task.WhenAll(ReloadAsync(system, key), ReloadAsync(system, key));

        Assert.Equal([409, 502], answers.Select(answer => answer.Status).Order());
    }

    [Fact]
    public async Task AKeyOpensNothingElse()
    {
        var key = await AddKeyAsync();
        using var client = _system.OpenClient();
        client.DefaultRequestHeaders.Add("X-Admin", key.Text);

        foreach (
            var path in (string[])["/api/accounts", "/api/crm/companies", "/api/api-keys", "/api/marketing/requests"]
        )
        {
            using var answer = await client.GetAsync(path, TestContext.Current.CancellationToken);
            Assert.Equal(HttpStatusCode.Unauthorized, answer.StatusCode);
        }
        // The exception from the rule about our own pages is only for one address.
        foreach (var path in (string[])["/api/accounts", "/api/api-keys", "/api/crm/lead-win", "/api/auth/sign-in"])
        {
            using var answer = await client.PostAsync(path, null, TestContext.Current.CancellationToken);
            Assert.Equal(HttpStatusCode.Forbidden, answer.StatusCode);
        }
    }

    [Fact]
    public async Task ServicesNeverGetTheKeyAndNothingLogsIt()
    {
        var key = await AddKeyAsync();
        var browser = await _system.SignInAsync(await _system.AddPersonAsync("sales"));
        using var answer = await browser.SendAsync(
            HttpMethod.Get,
            "/api/crm/companies",
            headers: ("x-admin", key.Text)
        );
        Assert.Equal(HttpStatusCode.OK, answer.StatusCode);
        await ReloadAsync(_system, key);

        // One question of the browser, and one for each service.
        Assert.Equal(6, _system.Forwarded.Count);
        Assert.DoesNotContain(_system.Forwarded, request => request.Headers.Contains("X-Admin"));
        var log = string.Join('\n', _system.Log);
        Assert.Contains("/internal/sql-contract/reload", log, StringComparison.Ordinal);
        Assert.DoesNotContain(key.Text[3..], log, StringComparison.Ordinal);
        Assert.DoesNotContain(Convert.ToHexString(key.Hash), log, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(Convert.ToBase64String(key.Hash), log, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ARevokedKeyAndABlockedPersonAreRefusedFromTheNextRequest()
    {
        var revoked = await AddKeyAsync();
        var adam = await _system.AddPersonAsync("admin");
        var blocked = await database.AddKeyAsync(adam);
        Assert.Equal(502, (await ReloadAsync(_system, revoked)).Status);
        Assert.Equal(502, (await ReloadAsync(_system, blocked)).Status);

        await using var admin = await database.OpenAsync("postgres");
        await admin.ActAsAsync((await _system.AddPersonAsync("admin")).Id);
        await admin.ExecuteAsync("call auth_internal.api_key_revoke(@id)", new { id = revoked.Id });
        await admin.ExecuteAsync("update auth.users set is_active = false where id = @id", new { id = adam.Id });

        Assert.Equal(401, (await ReloadAsync(_system, revoked)).Status);
        Assert.Equal(401, (await ReloadAsync(_system, blocked)).Status);
    }

    private async Task<TestKey> AddKeyAsync() => await database.AddKeyAsync(await _system.AddPersonAsync("admin"));

    /// <summary>As a pipeline does: without a cookie and without an origin.</summary>
    private static async Task<(int Status, JsonElement Body)> ReloadAsync(StudioSystem system, TestKey key)
    {
        using var client = system.OpenClient();
        client.DefaultRequestHeaders.Add("X-Admin", key.Text);
        using var answer = await client.PostAsync(Reload, null, TestContext.Current.CancellationToken);
        var text = await answer.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        return ((int)answer.StatusCode, JsonElement.Parse(text));
    }

    /// <summary>The names in their order, with a minus before those that failed.</summary>
    private static string Summary(JsonElement results) =>
        string.Join(
            ' ',
            results
                .EnumerateArray()
                .Select(one => (one.GetProperty("succeeded").GetBoolean() ? "" : "-") + one.GetProperty("name"))
        );

    private async Task RunAsync(string sql)
    {
        await using var admin = await database.OpenAsync("postgres");
        await admin.ExecuteAsync($"set role app_owner; {sql}");
    }
}
