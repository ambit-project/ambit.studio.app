namespace Studio.Crm.Tests.Api;

/// <summary>The way from the address to the procedure. The rules themselves are tested in the database.</summary>
public sealed class CrmApiTests(TestDatabase database) : IAsyncLifetime
{
    private readonly Service _service = Service.Start<Program>(database);
    private ServiceClient _anna = null!;

    public async ValueTask InitializeAsync() =>
        _anna = await ServiceClient.StartAsync(_service, "crm", database, "sales");

    public async ValueTask DisposeAsync()
    {
        _anna.Dispose();
        await _service.DisposeAsync();
    }

    [Fact]
    public Task TheDescriptionOfTheCrmIsUpToDate() => ApiDescription.AssertUpToDateAsync(_service, "crm");

    [Fact]
    public async Task FromACompanyToAWonLead()
    {
        var name = $"Company {Guid.NewGuid()}";
        var company = await _anna.CreateAsync("company-create", new { name });
        var (_, found) = await _anna.GetAsync($"companies?q={name[8..]}");
        Assert.Equal(company, Assert.Single(found.GetProperty("items").EnumerateArray()).GetProperty("id").GetGuid());

        var lead = await _anna.CreateAsync(
            "lead-create",
            new
            {
                companyId = company,
                title = "A new page",
                estimatedValue = 1000.5,
            }
        );
        var (_, before) = await _anna.GetAsync($"leads/{lead}");
        Assert.Equal(1000.5m, before.GetProperty("estimatedValue").GetDecimal());

        var win = new { id = lead, rowVersion = before.GetProperty("rowVersion").GetInt64() };
        Assert.Equal(200, (await _anna.PostAsync("lead-win", win)).Status);
        Assert.Equal(
            (409, "U1901"),
            ServiceClient.Refusal(await _anna.PostAsync("lead-win", win with { rowVersion = 1 }))
        );

        var (_, clients) = await _anna.GetAsync($"clients/{company}");
        Assert.Equal(name, clients.GetProperty("name").GetString());
    }

    [Fact]
    public async Task ARefusalPointsAtTheField()
    {
        var answer = await _anna.PostAsync("company-create", new { name = "Company", taxId = "1234567890" });

        Assert.Equal((400, "U1061"), ServiceClient.Refusal(answer));
        Assert.Equal(
            answer.Body.GetProperty("detail").GetString(),
            answer.Body.GetProperty("errors").GetProperty("taxId")[0].GetString()
        );
    }

    [Fact]
    public async Task SomebodyElsesLeadDoesNotExist()
    {
        using var piotr = await ServiceClient.StartAsync(_service, "crm", database, "sales");
        using var ewa = await ServiceClient.StartAsync(_service, "crm", database, "sales_manager");
        var company = await _anna.CreateAsync("company-create", new { name = "Company" });
        var lead = await _anna.CreateAsync(
            "lead-create",
            new
            {
                companyId = company,
                title = "Mine",
                estimatedValue = 1,
            }
        );

        Assert.Equal(200, (await _anna.GetAsync($"leads/{lead}")).Status);
        Assert.Equal(404, (await piotr.GetAsync($"leads/{lead}")).Status);
        Assert.Equal(200, (await ewa.GetAsync($"leads/{lead}")).Status);
        Assert.Equal(404, (await piotr.PostAsync("lead-win", new { id = lead, rowVersion = 1 })).Status);
    }

    /// <summary>The numbers and versions go through JSON here, unlike in the tests of the rules.</summary>
    [Fact]
    public async Task FromALeadToAnApprovedOffer()
    {
        using var piotr = await ServiceClient.StartAsync(_service, "crm", database, "sales");
        var company = await _anna.CreateAsync("company-create", new { name = "Company" });
        var lead = await _anna.CreateAsync(
            "lead-create",
            new
            {
                companyId = company,
                title = "A new page",
                estimatedValue = 1,
            }
        );
        var offer = await _anna.CreateAsync(
            "offer-create",
            new { leadId = lead, validUntil = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(30)) }
        );
        var (_, draft) = await _anna.GetAsync($"offers/{offer}");
        var (status, line) = await _anna.PostAsync(
            "offer-line-add",
            new
            {
                offerId = offer,
                description = "Pages",
                quantity = 2.5,
                unitPrice = 100.1,
                rowVersion = draft.GetProperty("rowVersion").GetInt64(),
            }
        );
        Assert.True(status == 200, line.ToString());

        var approve = new { id = offer, rowVersion = line.GetProperty("rowVersion").GetInt64() };
        Assert.Equal(404, (await piotr.PostAsync("offer-approve", approve)).Status);
        Assert.Equal(200, (await _anna.PostAsync("offer-approve", approve)).Status);
        Assert.Equal((409, "U1901"), ServiceClient.Refusal(await _anna.PostAsync("offer-reopen", approve)));

        var (_, found) = await _anna.GetAsync($"offers?leadId={lead}&status=approved");
        Assert.Equal(
            250.25m,
            Assert.Single(found.GetProperty("items").EnumerateArray()).GetProperty("net").GetDecimal()
        );
        Assert.Equal(404, (await piotr.GetAsync($"offers/{offer}")).Status);
    }

    [Fact]
    public Task EverythingThatCanBeReadAnswers() =>
        _anna.AssertEverythingAnswersAsync(
            24,
            ("actions-by-person", "?from=2026-01-01&to=2026-01-31"),
            ("calendar", "?from=2026-01-01&to=2026-02-01"),
            ("companies-like-prospect", $"?prospectId={Guid.NewGuid()}"),
            ("companies-search", "?text=a"),
            ("sales-by-month", "?year=2026")
        );

    [Fact]
    public async Task WithoutThePermissionNobodyLearnsWhatIsHere()
    {
        using var delivery = await ServiceClient.StartAsync(_service, "crm", database, "delivery");

        Assert.Equal(403, (await delivery.GetAsync("companies")).Status);
        Assert.Equal(403, (await delivery.GetAsync("unknown")).Status);
        Assert.Equal(404, (await _anna.GetAsync("unknown")).Status);
    }
}
