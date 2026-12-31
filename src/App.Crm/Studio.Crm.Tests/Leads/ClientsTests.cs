namespace Studio.Crm.Tests.Leads;

/// <summary>How a company becomes a client.</summary>
public sealed class ClientsTests(TestDatabase database) : IAsyncLifetime
{
    private SalesPerson _anna = null!;
    private SalesPerson _piotr = null!;
    private SalesPerson _ewa = null!;

    public async ValueTask InitializeAsync()
    {
        _anna = await SalesPerson.StartAsync(database);
        _piotr = await SalesPerson.StartAsync(database);
        _ewa = await SalesPerson.StartAsync(database, "sales_manager");
    }

    public async ValueTask DisposeAsync()
    {
        await _anna.DisposeAsync();
        await _piotr.DisposeAsync();
        await _ewa.DisposeAsync();
    }

    [Fact]
    public async Task AWonLeadMakesTheCompanyAClientOnce()
    {
        var company = await _anna.AddCompanyAsync();
        await _anna.WinAsync(await _anna.AddLeadAsync(company));
        await _anna.WinAsync(await _anna.AddLeadAsync(company));

        Assert.Equal(
            company,
            await _piotr.Crm.OneAsync<Guid>("select id from crm_app.clients where id = @company", new { company })
        );
        await using var admin = await database.OpenAsync("postgres");
        Assert.Equal(
            "billing 1, delivery 1",
            await admin.OneAsync<string>(
                "select string_agg(consumer || ' ' || version, ', ' order by consumer) from crm.client_changes where client_id = @company",
                new { company }
            )
        );
    }

    [Fact]
    public async Task TwoSalesAtTheSameMomentMakeOneClient()
    {
        var company = await _anna.AddCompanyAsync();
        var first = await _anna.AddLeadAsync(company);
        var second = await _piotr.AddLeadAsync(company);

        await using var transaction = await _anna.Crm.BeginTransactionAsync(TestContext.Current.CancellationToken);
        await _anna.WinAsync(first);
        var waiting = _piotr.WinAsync(second);
        await database.WaitUntilBlockedAsync(_piotr.Crm);
        await transaction.CommitAsync(TestContext.Current.CancellationToken);
        await waiting;

        await using var admin = await database.OpenAsync("postgres");
        Assert.Equal(
            1,
            await admin.OneAsync<long>(
                "select count(*) from crm.client_changes where client_id = @company and consumer = 'delivery'",
                new { company }
            )
        );
    }
}
