namespace Studio.Delivery.Tests.Api;

/// <summary>The way from the address to the procedure. The rules themselves are tested in the database.</summary>
[Collection("service")]
public sealed class DeliveryApiTests(TestDatabase database) : IAsyncLifetime
{
    private readonly Service _service = Service.Start<Program>(database);
    private ServiceClient _tomek = null!;

    public async ValueTask InitializeAsync() =>
        _tomek = await ServiceClient.StartAsync(_service, "delivery", database, "delivery");

    public async ValueTask DisposeAsync()
    {
        _tomek.Dispose();
        await _service.DisposeAsync();
    }

    [Fact]
    public Task TheDescriptionOfDeliveryIsUpToDate() => ApiDescription.AssertUpToDateAsync(_service, "delivery");

    [Fact]
    public Task EverythingThatCanBeReadAnswers() =>
        _tomek.AssertEverythingAnswersAsync(11, ("clients-search", "?text=a"));

    [Fact]
    public async Task FromAClientToARenewedDomain()
    {
        await using var person = await ProjectPerson.StartAsync(database);
        var client = await person.AddClientAsync();
        var project = await _tomek.CreateAsync("project-create", new { clientId = client, name = "Shop" });
        var domain = new
        {
            projectId = project,
            kind = "domain",
            name = "Domain",
            netPrice = 49.5,
            billing = "yearly",
            domainName = "example.com",
            renewsOn = "2027-05-01",
        };
        var service = await _tomek.CreateAsync("service-add", domain);

        var (_, before) = await _tomek.GetAsync($"project-services/{service}");
        var renewal = new { id = service, rowVersion = before.GetProperty("rowVersion").GetInt64() };
        Assert.Equal(200, (await _tomek.PostAsync("service-renew", renewal)).Status);
        Assert.Equal((409, "U1901"), ServiceClient.Refusal(await _tomek.PostAsync("service-renew", renewal)));
        var (_, after) = await _tomek.GetAsync($"projects/{project}");
        Assert.Equal("2028-05-01", after.GetProperty("nextRenewalOn").GetString());

        var refused = await _tomek.PostAsync("service-add", domain with { domainName = "" });
        Assert.Equal((400, "U1051"), ServiceClient.Refusal(refused));
        Assert.True(refused.Body.GetProperty("errors").TryGetProperty("domainName", out _));
    }

    [Fact]
    public async Task AManagerOfSalesOnlyReads()
    {
        using var ewa = await ServiceClient.StartAsync(_service, "delivery", database, "sales_manager");
        using var anna = await ServiceClient.StartAsync(_service, "delivery", database, "sales");

        Assert.Equal(200, (await ewa.GetAsync("projects")).Status);
        var project = new { clientId = Guid.NewGuid(), name = "Shop" };
        Assert.Equal((403, "U1300"), ServiceClient.Refusal(await ewa.PostAsync("project-create", project)));
        Assert.Equal(403, (await anna.GetAsync("projects")).Status);
    }
}
