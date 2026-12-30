using System.Text.Json;

namespace Studio.Crm.Tests.Api;

/// <summary>The way from the address to the procedure. The rules themselves are tested in the database.</summary>
public sealed class CrmApiTests(TestDatabase database) : IAsyncLifetime
{
    private readonly Service _service = Service.Start<Program>(database);
    private CrmClient _anna = null!;

    public async ValueTask InitializeAsync() => _anna = await CrmClient.StartAsync(_service, database);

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
        var company = await CreateAsync("company-create", new { name });
        var (_, found) = await _anna.GetAsync($"companies?q={name[8..]}");
        Assert.Equal(company, Assert.Single(found.GetProperty("items").EnumerateArray()).GetProperty("id").GetGuid());

        var lead = await CreateAsync(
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
        Assert.Equal((409, "U1901"), Refusal(await _anna.PostAsync("lead-win", win with { rowVersion = 1 })));

        var (_, clients) = await _anna.GetAsync($"clients/{company}");
        Assert.Equal(name, clients.GetProperty("name").GetString());
    }

    [Fact]
    public async Task ARefusalPointsAtTheField()
    {
        var answer = await _anna.PostAsync("company-create", new { name = "Company", taxId = "1234567890" });

        Assert.Equal((400, "U1061"), Refusal(answer));
        Assert.Equal(
            answer.Body.GetProperty("detail").GetString(),
            answer.Body.GetProperty("errors").GetProperty("taxId")[0].GetString()
        );
    }

    [Fact]
    public async Task SomebodyElsesLeadDoesNotExist()
    {
        using var piotr = await CrmClient.StartAsync(_service, database);
        using var ewa = await CrmClient.StartAsync(_service, database, "sales_manager");
        var company = await CreateAsync("company-create", new { name = "Company" });
        var lead = await CreateAsync(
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

    /// <summary>Every address with GET answers, so each view and function works through the API.</summary>
    [Fact]
    public async Task EverythingThatCanBeReadAnswers()
    {
        using var client = _service.CreateClient();
        var document = JsonElement.Parse(
            await client.GetStringAsync("/openapi/crm.json", TestContext.Current.CancellationToken)
        );
        var needed = new Dictionary<string, string>
        {
            ["/api/crm/calendar"] = "?from=2026-01-01&to=2026-02-01",
            ["/api/crm/companies-search"] = "?text=a",
            ["/api/crm/sales-by-month"] = "?year=2026",
        };
        var paths = document
            .GetProperty("paths")
            .EnumerateObject()
            .Where(path =>
                path.Value.TryGetProperty("get", out _) && !path.Name.Contains('{', StringComparison.Ordinal)
            )
            .Select(path => path.Name)
            .ToList();
        Assert.True(paths.Count > 15);

        foreach (var path in paths)
        {
            var (status, body) = await _anna.GetAsync(path["/api/crm/".Length..] + needed.GetValueOrDefault(path));
            Assert.True(status == 200, $"{path}: {status} {body}");
        }
    }

    [Fact]
    public async Task WithoutThePermissionNobodyLearnsWhatIsHere()
    {
        using var delivery = await CrmClient.StartAsync(_service, database, "delivery");

        Assert.Equal(403, (await delivery.GetAsync("companies")).Status);
        Assert.Equal(403, (await delivery.GetAsync("unknown")).Status);
        Assert.Equal(404, (await _anna.GetAsync("unknown")).Status);
    }

    private async Task<Guid> CreateAsync(string procedure, object body)
    {
        var (status, answer) = await _anna.PostAsync(procedure, body);
        Assert.True(status == 200, answer.ToString());
        return answer.GetProperty("id").GetGuid();
    }

    private static (int, string?) Refusal((int Status, JsonElement Body) answer) =>
        (answer.Status, answer.Body.GetProperty("dbError").GetString());
}
