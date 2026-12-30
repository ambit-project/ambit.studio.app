namespace Studio.Crm.Tests.Companies;

public sealed class CompaniesTests(TestDatabase database) : IAsyncLifetime
{
    private SalesPerson _anna = null!;

    public async ValueTask InitializeAsync() => _anna = await SalesPerson.StartAsync(database);

    public ValueTask DisposeAsync() => _anna.DisposeAsync();

    [Fact]
    public async Task ATaxNumberIsSavedAsDigitsAndBelongsToOneCompany()
    {
        var taxId = SalesPerson.NewTaxId();
        var typed = $" PL {taxId[..3]}-{taxId[3..6]}-{taxId[6..8]}-{taxId[8..]}";
        var made = await _anna.Crm.CallAsync(
            "crm_app.company_create",
            ("name", "  Zażółć  "),
            ("id", null),
            ("tax_id", typed)
        );

        Assert.Equal(
            $"Zażółć {taxId}",
            await _anna.Crm.OneAsync($"select name || ' ' || tax_id from crm_app.companies where id = '{made["p_id"]}'")
        );
        await _anna.Crm.AssertCallRefusedAsync(
            "U1902",
            "tax_id",
            "crm_app.company_create",
            ("name", "Other"),
            ("id", null),
            ("tax_id", taxId)
        );
    }

    [Theory]
    [InlineData("tax_id", "5260250275", "U1061")]
    [InlineData("tax_id", "526025027", "U1061")]
    [InlineData("tax_id", "abc", "U1061")]
    [InlineData("tax_id", "526025O274", "U1061")]
    [InlineData("email", "nobody", "U1062")]
    [InlineData("email", "a@b c", "U1062")]
    [InlineData("phone", "123456789012345678901234567890123456789012345678901", "U1002")]
    public async Task AWrongFieldIsRefusedAtThatField(string field, string value, string code) =>
        await _anna.Crm.AssertCallRefusedAsync(
            code,
            field,
            "crm_app.company_create",
            ("name", "X"),
            ("id", null),
            (field, value)
        );

    [Fact]
    public async Task ACompanyNeedsAName()
    {
        foreach (var name in (string?[])[null, "", "  "])
        {
            await _anna.Crm.AssertCallRefusedAsync(
                "U1001",
                "name",
                "crm_app.company_create",
                ("name", name),
                ("id", null)
            );
        }
    }

    [Fact]
    public async Task AnOldVersionChangesNothing()
    {
        var company = await _anna.AddCompanyAsync("First");
        var version = await _anna.VersionAsync("companies", company);
        var changed = await _anna.Crm.CallAsync(
            "crm_app.company_update",
            ("id", company),
            ("name", "Second"),
            ("row_version", version)
        );

        Assert.Equal(await _anna.VersionAsync("companies", company), changed["p_row_version"]);
        await _anna.Crm.AssertCallRefusedAsync(
            "U1901",
            null,
            "crm_app.company_update",
            ("id", company),
            ("name", "Third"),
            ("row_version", version)
        );
        await _anna.Crm.AssertCallRefusedAsync(
            "U1403",
            null,
            "crm_app.company_update",
            ("id", Guid.NewGuid()),
            ("name", "Third"),
            ("row_version", version)
        );
        Assert.Equal("Second", await _anna.Crm.OneAsync($"select name from crm_app.companies where id = '{company}'"));
    }

    [Fact]
    public async Task SavingWithoutAChangeLeavesNoTrace()
    {
        var company = await _anna.AddCompanyAsync("Same");
        var version = await _anna.VersionAsync("companies", company);

        await _anna.Crm.CallAsync(
            "crm_app.company_update",
            ("id", company),
            ("name", " Same "),
            ("row_version", version)
        );

        Assert.Equal(version, await _anna.VersionAsync("companies", company));
        Assert.Equal(
            """Test Person {} -> {"name": "Same", "email": null, "phone": null, "tax_id": null, "address": null, "client_since": null}""",
            await _anna.Crm.OneAsync(
                $"""
                select format('%s %s -> %s', actor_name, before, after) from crm_app.company_changes
                where company_id = '{company}'
                """
            )
        );
    }

    [Fact]
    public async Task OnlyANewNameOfAClientGoesToDelivery()
    {
        var company = await _anna.AddCompanyAsync("Before");
        await RenameAsync("Still not a client", null);
        await _anna.WinAsync(await _anna.AddLeadAsync(company));
        await RenameAsync("Still not a client", "123");
        await RenameAsync("Client", "123");

        await using var admin = await database.OpenAsync("postgres");
        Assert.Equal(
            ["1 Still not a client", "2 Client"],
            await admin.RowsAsync(
                $"select version || ' ' || name from crm.client_changes where client_id = '{company}' order by version"
            )
        );

        async Task RenameAsync(string name, string? phone) =>
            await _anna.Crm.CallAsync(
                "crm_app.company_update",
                ("id", company),
                ("name", name),
                ("row_version", await _anna.VersionAsync("companies", company)),
                ("phone", phone)
            );
    }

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

    [Fact]
    public async Task InASearchTheSpecialCharactersMeanThemselves()
    {
        var mark = Guid.NewGuid().ToString("N");
        await _anna.AddCompanyAsync($"100% {mark}");
        await _anna.AddCompanyAsync($"100x {mark}");

        Assert.Equal(
            [$"100% {mark}"],
            await _anna.Crm.RowsAsync($"select name from crm_app.companies_search('0% {mark}')")
        );
        Assert.Equal("1", await _anna.Crm.OneAsync($"select total::text from crm_app.companies_count('0% {mark}')"));
        Assert.Equal("2", await _anna.Crm.OneAsync($"select total::text from crm_app.companies_count('{mark}')"));
    }

    /// <summary>As the service asks, through the view. The rows are never committed.</summary>
    [Theory]
    [InlineData("select id from crm_app.companies where name ilike '%zażółć%' or tax_id ilike '%zażółć%'")]
    [InlineData("select id from crm_app.leads where company_name ilike '%zażółć%'")]
    public async Task ASearchUsesTheIndex(string sql)
    {
        await using var admin = await database.OpenAsync("postgres");
        await using var transaction = await admin.BeginTransactionAsync(TestContext.Current.CancellationToken);
        await admin.ExecuteAsync(
            """
            -- Without triggers, and without a lock that others would wait for.
            set local session_replication_role = replica;
            insert into crm.companies (name, created_by) select 'Company ' || md5(i::text), uuidv7() from generate_series(1, 20000) i;
            insert into crm.companies (name, created_by) values ('Zażółć', uuidv7());
            insert into crm.leads (company_id, title, owner_id, estimated_value, currency_code)
            select id, 'Lead', uuidv7(), 1, 'PLN' from crm.companies;
            -- As autovacuum does. New rows wait in a list that every search would have to read.
            select gin_clean_pending_list('crm.ix_companies_search');
            analyze crm.companies, crm.leads;
            set local role studio_crm;
            """
        );

        Assert.Contains("ix_companies_search", string.Join('\n', await admin.RowsAsync($"explain {sql}")));
    }
}
