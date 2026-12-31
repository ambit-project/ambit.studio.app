namespace Studio.Crm.Tests;

public sealed class PermissionsTests(TestDatabase database) : IAsyncLifetime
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
    public async Task WithoutThePermissionNothingIsWritten()
    {
        await using var delivery = await SalesPerson.StartAsync(database, "delivery");
        var lead = await _anna.AddLeadAsync();
        // Every procedure of the CRM, so a new one cannot forget the question.
        var procedures = await _anna.Crm.RowsAsync<string>(
            """
            select format('call crm_app.%I(%s)', p.proname,
                          (select string_agg('null::' || format_type(t, null), ', ')
                           from unnest(coalesce(p.proallargtypes, p.proargtypes::oid[])) t))
            from pg_proc p where p.pronamespace = 'crm_app'::regnamespace and p.prokind = 'p' order by p.proname
            """
        );

        Assert.Equal(35, procedures.Count);
        foreach (var procedure in procedures)
        {
            await delivery.Crm.AssertRefusedAsync("U1300", procedure);
        }
        Assert.Equal("new", await _anna.StageAsync(lead));
    }
}
