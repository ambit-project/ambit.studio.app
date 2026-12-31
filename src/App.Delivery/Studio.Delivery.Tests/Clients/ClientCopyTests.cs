namespace Studio.Delivery.Tests.Clients;

/// <summary>One after another with the other tests that run the service, because each of them copies clients.</summary>
[Collection("service")]
public sealed class ClientCopyTests(TestDatabase database) : IAsyncLifetime
{
    private ProjectPerson _tomek = null!;

    public async ValueTask InitializeAsync() => _tomek = await ProjectPerson.StartAsync(database);

    public ValueTask DisposeAsync() => _tomek.DisposeAsync();

    [Fact]
    public async Task AnOlderChangeOrTheSameAgainDoesNothing()
    {
        var client = Guid.CreateVersion7();
        await _tomek.ApplyAsync(client, 2, "Second");
        await _tomek.ApplyAsync(client, 1, "First", isActive: false);
        await _tomek.ApplyAsync(client, 2, "Again", isActive: false);
        Assert.Equal("Second true", await ClientAsync(client));

        await _tomek.ApplyAsync(client, 3, "Third", isActive: false);
        Assert.Equal("Third false", await ClientAsync(client));
    }

    /// <summary>The service cannot write for a while, and nothing is lost.</summary>
    [Fact]
    public async Task TheServiceCopiesAChangeAlsoAfterAFailure()
    {
        var token = TestContext.Current.CancellationToken;
        var log = new ServiceLog();
        await using var service = Service.Start<Program>(database, replace: log.Keep);
        using var client = service.CreateClient();
        await using var admin = await database.OpenAsync("postgres");
        await admin.ActAsAsync(_tomek.Id);
        var id = await admin.OneAsync<Guid>(
            "insert into crm.companies (name, country_code, created_by) values ('Oak', 'PL', @tomek) returning id",
            new { tomek = _tomek.Id }
        );
        await ChangeAsync(admin, 1, "Oak");
        await UntilAsync(async () => await ClientAsync(id) == "Oak true");
        Assert.Equal("Healthy", await client.GetStringAsync("/health/ready", token));

        await using (var transaction = await admin.BeginTransactionAsync(token))
        {
            await admin.ExecuteAsync("select from delivery.clients where id = @id for update", new { id });
            await using var other = await database.OpenAsync("postgres");
            await ChangeAsync(other, 2, "Oak and Sons");
            await UntilAsync(() =>
                Task.FromResult(log.Lines.Any(line => line.Contains("not copied", StringComparison.Ordinal)))
            );
            Assert.Equal("Oak true", await ClientAsync(id));
            // Something to look at, but the service still answers with success.
            Assert.Equal("Degraded", await client.GetStringAsync("/health/ready", token));
            await transaction.RollbackAsync(token);
        }

        await UntilAsync(async () => await ClientAsync(id) == "Oak and Sons true");

        Task ChangeAsync(Npgsql.NpgsqlConnection connection, int version, string name) =>
            connection.ExecuteAsync(
                """
                insert into crm.client_changes (consumer, client_id, version, name, is_active, created_at)
                values ('delivery', @id, @version, @name, true, now() - interval '2 minutes')
                """,
                new
                {
                    id,
                    version,
                    name,
                }
            );
    }

    private async Task<string> ClientAsync(Guid id) =>
        string.Concat(
            await _tomek.Delivery.RowsAsync<string>(
                "select name || ' ' || is_active::text from delivery_app.clients where id = @id",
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
