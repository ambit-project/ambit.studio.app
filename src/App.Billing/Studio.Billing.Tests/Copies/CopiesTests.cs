using Npgsql;

namespace Studio.Billing.Tests.Copies;

/// <summary>All tests of billing go one after another: there is one counter of invoices, and each service copies.</summary>
[Collection("billing")]
public sealed class CopiesTests(TestDatabase database) : IAsyncLifetime
{
    private NpgsqlConnection _billing = null!;
    private NpgsqlConnection _admin = null!;

    public async ValueTask InitializeAsync()
    {
        _billing = await database.OpenAsync("app");
        _admin = await database.OpenAsync("postgres");
        await _admin.ActAsAsync((await database.AddPersonAsync(["delivery"])).Id);
    }

    public async ValueTask DisposeAsync()
    {
        await _billing.DisposeAsync();
        await _admin.DisposeAsync();
    }

    [Fact]
    public async Task AnOlderChangeOfAClientOrTheSameAgainDoesNothing()
    {
        var client = Guid.CreateVersion7();
        await ApplyAsync(2, "Second");
        await ApplyAsync(1, "First");
        await ApplyAsync(2, "Again");
        Assert.Equal("Second 123 Street PL a@b.example true", await ClientAsync(client));

        await ApplyAsync(3, "Third");
        Assert.Equal("Third 123 Street PL a@b.example true", await ClientAsync(client));

        Task ApplyAsync(int version, string name) =>
            _billing.ExecuteAsync(
                "call billing_internal.client_apply(@client, @version, @name, true, '123', 'Street', 'PL', 'a@b.example')",
                new
                {
                    client,
                    version,
                    name,
                }
            );
    }

    [Fact]
    public async Task AChargeIsTakenOnceAndOnlyWhenItIsSaved()
    {
        var token = TestContext.Current.CancellationToken;
        var charge = await AddChargeAsync(Guid.CreateVersion7(), "null");
        await using var other = await database.OpenAsync("app");

        await using (var interrupted = await _billing.BeginTransactionAsync(token))
        {
            Assert.Contains(charge, await TakeAsync(_billing));
            // Another copy of the service does not wait, and does not get the same.
            Assert.DoesNotContain(charge, await TakeAsync(other));
            await interrupted.RollbackAsync(token);
        }

        Assert.Contains(charge, await TakeAsync(other));
        Assert.DoesNotContain(charge, await TakeAsync(_billing));

        static Task<List<Guid>> TakeAsync(NpgsqlConnection connection) =>
            connection.RowsAsync<Guid>("select id from delivery_feed.charges_take(1000)");
    }

    /// <summary>The charge comes first and waits. Nothing is lost, and other copies go on.</summary>
    [Fact]
    public async Task AChargeWaitsForItsClient()
    {
        var log = new ServiceLog();
        await using var service = Service.Start<Program>(database, replace: log.Keep);
        using var http = service.CreateClient();
        var client = Guid.CreateVersion7();
        var charge = await AddChargeAsync(client, "'[2027-05-01,2027-06-01)'");
        await UntilAsync(() =>
            Task.FromResult(log.Lines.Any(line => line.Contains("charges was not copied", StringComparison.Ordinal)))
        );
        Assert.Equal("", await ChargeAsync(charge));
        // Something to look at, but the service still answers with success.
        Assert.Equal("Degraded", await http.GetStringAsync("/health/ready", TestContext.Current.CancellationToken));

        await _admin.ExecuteAsync(
            """
            insert into crm.companies (id, name, created_by) values (@client, 'Oak', @client);
            insert into crm.client_changes (consumer, client_id, version, name, is_active, country_code)
            values ('billing', @client, 1, 'Oak', true, 'PL')
            """,
            new { client }
        );

        await UntilAsync(async () => await ChargeAsync(charge) != "");
        Assert.Equal("Oak Hosting 30.5 PLN 2027-05-01 2027-06-01", await ChargeAsync(charge));
        var work = await AddChargeAsync(client, "null");
        await UntilAsync(async () => await ChargeAsync(work) != "");
        Assert.Equal("Oak Hosting 30.5 PLN", await ChargeAsync(work));
        // The view shows the same for a period without a beginning and an end, which is not the same as none.
        Assert.True(
            await _admin.OneAsync<bool>("select period is null from billing.charges where id = @work", new { work })
        );
        Assert.Equal("Healthy", await http.GetStringAsync("/health/ready", TestContext.Current.CancellationToken));
    }

    /// <summary>As delivery writes it, two minutes ago.</summary>
    private async Task<Guid> AddChargeAsync(Guid client, string period)
    {
        var charge = Guid.CreateVersion7();
        await _admin.ExecuteAsync(
            $"""
            insert into delivery.clients (id, name, is_active, version) values (@client, 'Oak', true, 1) on conflict do nothing;
            with project as (
                insert into delivery.projects (code, name, client_id, manager_id)
                values (left(@charge::text, 8) || right(@charge::text, 10), 'Shop', @client, @client) returning id
            ), service as (
                insert into delivery.project_services (project_id, kind, name, net_price, currency_code, billing, renews_on)
                select id, 'cloud', 'Hosting', 30.5, 'PLN', 'monthly', '2027-06-01' from project returning id
            )
            insert into delivery.charges (id, service_id, name, net_price, currency_code, period, created_at)
            select @charge, id, 'Hosting', 30.5, 'PLN', {period}, now() - interval '2 minutes' from service
            """,
            new { client, charge }
        );
        return charge;
    }

    private async Task<string> ClientAsync(Guid id) =>
        string.Concat(
            await _billing.RowsAsync<string>(
                "select concat_ws(' ', name, tax_id, address, country_code, email, is_active::text) from billing_app.clients where id = @id",
                new { id }
            )
        );

    private async Task<string> ChargeAsync(Guid id) =>
        string.Concat(
            await _billing.RowsAsync<string>(
                """
                select concat_ws(' ', client_name, name, trim_scale(net_price), currency_code, period_from, period_to)
                from billing_app.charges where id = @id
                """,
                new { id }
            )
        );

    private static async Task UntilAsync(Func<Task<bool>> isTrue)
    {
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        while (!await isTrue())
        {
            await Task.Delay(50, limit.Token);
        }
    }
}
