namespace Studio.Crm.Tests.Companies;

public sealed class NotesTests(TestDatabase database) : IAsyncLifetime
{
    private SalesPerson _anna = null!;

    public async ValueTask InitializeAsync() => _anna = await SalesPerson.StartAsync(database);

    public ValueTask DisposeAsync() => _anna.DisposeAsync();

    [Fact]
    public async Task ANoteIsDeletedByItsAuthorOrAManager()
    {
        await using var piotr = await SalesPerson.StartAsync(database);
        await using var ewa = await SalesPerson.StartAsync(database, "sales_manager");
        var company = await _anna.AddCompanyAsync();
        var first = await WriteAsync();
        var second = await WriteAsync();

        await piotr.Crm.AssertCallRefusedAsync("U1302", null, "crm_app.note_delete", ("id", first));
        await _anna.Crm.CallAsync("crm_app.note_delete", ("id", first));
        await ewa.Crm.CallAsync("crm_app.note_delete", ("id", second));
        await ewa.Crm.AssertCallRefusedAsync("U1406", null, "crm_app.note_delete", ("id", second));

        Assert.Empty(await _anna.Crm.RowsAsync($"select body from crm_app.notes where company_id = '{company}'"));

        async Task<object?> WriteAsync() =>
            (
                await _anna.Crm.CallAsync(
                    "crm_app.note_create",
                    ("company_id", company),
                    ("body", "They call back in May."),
                    ("id", null)
                )
            )["p_id"];
    }
}
