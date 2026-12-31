namespace Studio.Crm.Tests.Prospects;

public sealed class ProspectFieldsTests(TestDatabase database) : IAsyncLifetime
{
    private SalesPerson _lena = null!;
    private SalesPerson _anna = null!;

    public async ValueTask InitializeAsync()
    {
        _lena = await SalesPerson.StartAsync(database, "presales");
        _anna = await SalesPerson.StartAsync(database);
    }

    public async ValueTask DisposeAsync()
    {
        await _lena.DisposeAsync();
        await _anna.DisposeAsync();
    }

    [Fact]
    public async Task AProspectIsNotACompanyYet()
    {
        var name = $"Oak {Guid.NewGuid():N}";
        var prospect = await _lena.AddProspectAsync(
            new()
            {
                ["name"] = $" {name} ",
                ["website"] = "Oak.example/About",
                ["note"] = "Opens a second shop",
            }
        );

        Assert.Equal(
            $"{name} - https://oak.example/About hot new {_lena.Id}",
            await _lena.Crm.OneAsync<string>(
                """
                select concat_ws(' ', name, coalesce(tax_id, '-'), website, temperature, status, created_by)
                from presales_app.prospects where id = @prospect
                """,
                new { prospect }
            )
        );
        Assert.Equal(
            0,
            await _anna.Crm.OneAsync<long>("select total from crm_app.companies_count(p_q => @name)", new { name })
        );
    }

    [Theory]
    [InlineData("name", null, "U1001")]
    [InlineData("name", "  ", "U1001")]
    [InlineData("temperature", null, "U1066")]
    [InlineData("temperature", "warm", "U1066")]
    [InlineData("tax_id", "5260250275", "U1061")]
    [InlineData("website", "javascript:alert(1)", "U1094")]
    [InlineData("website", "https://bank.example@other.example", "U1094")]
    [InlineData("website", "bank.example@other.example", "U1094")]
    [InlineData("website", "ftp://oak.example", "U1094")]
    [InlineData("website", "oak", "U1094")]
    [InlineData("website", "https://oak.example/a b", "U1094")]
    public async Task AWrongFieldIsRefusedAtThatField(string field, string? value, string code) =>
        await _lena.Crm.AssertCallRefusedAsync(
            code,
            field,
            "presales_app.prospect_create",
            new Dictionary<string, object?>
            {
                ["name"] = "Oak",
                ["temperature"] = "cold",
                [field] = value,
            },
            "id"
        );

    [Fact]
    public async Task ATooLongNoteIsRefused() =>
        await _lena.Crm.AssertCallRefusedAsync(
            "U1002",
            "note",
            "presales_app.prospect_create",
            new
            {
                name = "Oak",
                temperature = "hot",
                note = new string('a', 1001),
            },
            "id"
        );

    [Fact]
    public async Task ACompanyIsAddedOnlyOnce()
    {
        var known = SalesPerson.NewTaxId();
        await _anna.Crm.CreateAsync("crm_app.company_create", new { name = "Secret name", tax_id = known });
        await AssertTakenAsync(known, "This company is already in the CRM.");

        var found = SalesPerson.NewTaxId();
        var first = await _lena.AddProspectAsync(new() { ["tax_id"] = found });
        await AssertTakenAsync(found, "This company is already on the list.");

        // After a refusal it may be found again, and then the old one cannot come back.
        await _anna.ProspectAsync("reject", first, new() { ["reason"] = "No budget" });
        await _lena.AddProspectAsync(new() { ["tax_id"] = found });
        await _anna.AssertProspectRefusedAsync("U1902", "tax_id", "restore", first);

        async Task AssertTakenAsync(string taxId, string text)
        {
            var error = await Assert.ThrowsAsync<Npgsql.PostgresException>(() =>
                _lena.AddProspectAsync(new() { ["tax_id"] = taxId })
            );
            Assert.Equal(("U1902", "tax_id", text), (error.SqlState, error.ColumnName, error.MessageText));
        }
    }

    [Fact]
    public async Task TheAuthorCorrectsItUntilSomebodyTakesIt()
    {
        await using var other = await SalesPerson.StartAsync(database, "presales");
        var prospect = await _lena.AddProspectAsync(new() { ["tax_id"] = SalesPerson.NewTaxId() });
        var cold = new Dictionary<string, object?> { ["name"] = "Oak", ["temperature"] = "cold" };

        await _lena.ProspectAsync("update", prospect, cold);
        var version = await _lena.ProspectVersionAsync(prospect);
        await _lena.ProspectAsync("update", prospect, cold);
        Assert.Equal(version, await _lena.ProspectVersionAsync(prospect));
        await other.AssertProspectRefusedAsync("U1304", null, "update", prospect, cold);
        await _anna.AssertProspectRefusedAsync("U1304", null, "update", prospect, cold);

        await _anna.ProspectAsync("take", prospect);
        await _lena.AssertProspectRefusedAsync("U1304", null, "update", prospect, cold);
        await _anna.ProspectAsync("update", prospect, new(cold) { ["temperature"] = "hot" });

        Assert.Equal(
            ["{\"tax_id\": null, \"temperature\": \"cold\"}", "{\"temperature\": \"hot\"}"],
            await _lena.Crm.RowsAsync<string>(
                """
                select after::text from presales_app.prospect_changes
                where prospect_id = @prospect and before ? 'temperature' order by id
                """,
                new { prospect }
            )
        );
    }

    [Fact]
    public async Task TheListAndTheCountFindTheSame()
    {
        var phrase = $"{Guid.NewGuid():N}";
        var names = new[] { "a", "b", "c" };
        var added = new List<Guid>();
        foreach (var name in names)
        {
            added.Add(
                await _lena.AddProspectAsync(
                    new() { ["name"] = $"{phrase} {name}", ["temperature"] = name == "a" ? "hot" : "cold" }
                )
            );
        }
        await _anna.ProspectAsync("take", added[1]);
        await _anna.ProspectAsync("reject", added[2], new() { ["reason"] = "Closed" });

        await AssertFoundAsync(3, "true", "p_status => null");
        await AssertFoundAsync(1, "temperature = 'hot'", "p_temperature => 'hot'");
        await AssertFoundAsync(2, "is_open", "p_is_open => true");
        await AssertFoundAsync(1, "status = 'rejected'", "p_status => 'rejected'");
        await AssertFoundAsync(1, "taker_id = @anna", "p_taker_id => @anna");
        await AssertFoundAsync(3, "created_by = @lena", "p_created_by => @lena");

        async Task AssertFoundAsync(int expected, string where, string argument)
        {
            var sought = new
            {
                phrase,
                anna = _anna.Id,
                lena = _lena.Id,
            };
            Assert.Equal(
                expected,
                await _lena.Crm.OneAsync<long>(
                    $"select count(*) from presales_app.prospects where name like @phrase || '%' and {where}",
                    sought
                )
            );
            Assert.Equal(
                expected,
                await _lena.Crm.OneAsync<long>(
                    $"select total from presales_app.prospects_count(p_q => @phrase, {argument})",
                    sought
                )
            );
        }
    }
}
