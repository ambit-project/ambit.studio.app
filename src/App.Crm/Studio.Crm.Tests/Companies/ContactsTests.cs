namespace Studio.Crm.Tests.Companies;

public sealed class ContactsTests(TestDatabase database) : IAsyncLifetime
{
    private SalesPerson _anna = null!;

    public async ValueTask InitializeAsync() => _anna = await SalesPerson.StartAsync(database);

    public ValueTask DisposeAsync() => _anna.DisposeAsync();

    [Fact]
    public async Task AContactIsAddedChangedAndRemoved()
    {
        var company = await _anna.AddCompanyAsync();
        var contact = (Guid)
            (
                await _anna.Crm.CallAsync(
                    "crm_app.contact_create",
                    ("company_id", company),
                    ("name", "Jan"),
                    ("id", null),
                    ("email", "jan@example.com")
                )
            )["p_id"]!;
        var changed = await _anna.Crm.CallAsync(
            "crm_app.contact_update",
            ("id", contact),
            ("name", "Jan Nowak"),
            ("row_version", await _anna.VersionAsync("contacts", contact)),
            ("position", "Owner")
        );

        Assert.Equal(
            "Jan Nowak, Owner, -",
            await _anna.Crm.OneAsync(
                $"select concat_ws(', ', name, position, coalesce(email, '-')) from crm_app.contacts where company_id = '{company}'"
            )
        );
        await _anna.Crm.CallAsync("crm_app.contact_delete", ("id", contact), ("row_version", changed["p_row_version"]));
        Assert.Empty(await _anna.Crm.RowsAsync($"select name from crm_app.contacts where company_id = '{company}'"));
        await _anna.Crm.AssertCallRefusedAsync(
            "U1026",
            "company_id",
            "crm_app.contact_create",
            ("company_id", Guid.NewGuid()),
            ("name", "Jan"),
            ("id", null)
        );
    }
}
