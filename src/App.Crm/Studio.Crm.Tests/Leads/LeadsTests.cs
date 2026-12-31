namespace Studio.Crm.Tests.Leads;

public sealed class LeadsTests(TestDatabase database) : IAsyncLifetime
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

    [Theory]
    [InlineData(-1.0, "PLN", "U1024", "estimated_value")]
    [InlineData(1e15, "PLN", "U1024", "estimated_value")]
    [InlineData(1.0, "GBP", "U1025", "currency_code")]
    public async Task AValueHasItsLimits(double value, string currency, string code, string column) =>
        await _anna.Crm.AssertCallRefusedAsync(
            code,
            column,
            "crm_app.lead_create",
            new
            {
                company_id = await _anna.AddCompanyAsync(),
                title = "X",
                estimated_value = (decimal)value,
                currency_code = currency,
            },
            "id"
        );
}
