namespace Studio.Crm.Tests.Api;

/// <summary>The second door to the CRM: pre-sales gets in here, and not to companies and leads.</summary>
public sealed class PresalesApiTests(TestDatabase database) : IAsyncLifetime
{
    private readonly Service _service = Service.Start<Program>(database);
    private ServiceClient _lena = null!;
    private ServiceClient _anna = null!;

    public async ValueTask InitializeAsync()
    {
        _lena = await ServiceClient.StartAsync(_service, "presales", database, "presales");
        _anna = await ServiceClient.StartAsync(_service, "presales", database, "sales");
    }

    public async ValueTask DisposeAsync()
    {
        _lena.Dispose();
        _anna.Dispose();
        await _service.DisposeAsync();
    }

    [Fact]
    public Task TheDescriptionOfPreSalesIsUpToDate() => ApiDescription.AssertUpToDateAsync(_service, "presales");

    [Fact]
    public Task EverythingThatCanBeReadAnswers() => _lena.AssertEverythingAnswersAsync(4);

    [Fact]
    public async Task FromAProspectToACompany()
    {
        var prospect = await _lena.CreateAsync("prospect-create", new { name = "Oak", temperature = "hot" });
        var (_, seen) = await _anna.GetAsync($"prospects/{prospect}");
        var take = new { id = prospect, rowVersion = seen.GetProperty("rowVersion").GetInt64() };
        Assert.Equal((403, "U1300"), ServiceClient.Refusal(await _lena.PostAsync("prospect-take", take)));
        var (_, taken) = await _anna.PostAsync("prospect-take", take);
        Assert.Equal((409, "U1981"), ServiceClient.Refusal(await _anna.PostAsync("prospect-take", take)));

        var (status, converted) = await _anna.PostAsync(
            "prospect-convert",
            new
            {
                id = prospect,
                rowVersion = taken.GetProperty("rowVersion").GetInt64(),
                name = "Oak Ltd",
            }
        );

        Assert.True(status == 200, converted.ToString());
        var (_, after) = await _lena.GetAsync($"prospects/{prospect}");
        Assert.Equal(converted.GetProperty("companyId").GetGuid(), after.GetProperty("companyId").GetGuid());
    }

    [Fact]
    public async Task PreSalesDoesNotGetToTheCrm()
    {
        using var crm = await ServiceClient.StartAsync(_service, "crm", database, "presales");
        using var delivery = await ServiceClient.StartAsync(_service, "presales", database, "delivery");

        Assert.Equal(403, (await crm.GetAsync("companies")).Status);
        Assert.Equal(403, (await crm.GetAsync("leads")).Status);
        Assert.Equal(403, (await crm.GetAsync($"companies-like-prospect?prospectId={Guid.NewGuid()}")).Status);
        Assert.Equal(403, (await delivery.GetAsync("prospects")).Status);
    }
}
