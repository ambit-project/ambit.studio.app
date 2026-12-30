namespace Studio.Billing.Tests.Api;

[Collection("service")]
public sealed class BillingApiTests(TestDatabase database) : IAsyncLifetime
{
    private readonly Service _service = Service.Start<Program>(database);

    public ValueTask InitializeAsync() => ValueTask.CompletedTask;

    public ValueTask DisposeAsync() => _service.DisposeAsync();

    [Fact]
    public Task TheDescriptionOfBillingIsUpToDate() => ApiDescription.AssertUpToDateAsync(_service, "billing");

    [Fact]
    public async Task EverythingThatCanBeReadAnswers()
    {
        using var accountant = await ServiceClient.StartAsync(_service, "billing", database, "accountant");
        await accountant.AssertEverythingAnswersAsync(2);
    }

    [Theory]
    [InlineData("accountant", 200)]
    [InlineData("sales_manager", 200)]
    [InlineData("sales", 403)]
    [InlineData("delivery", 403)]
    [InlineData("admin", 403)]
    public async Task OnlySomeRolesSeeIt(string role, int status)
    {
        using var client = await ServiceClient.StartAsync(_service, "billing", database, role);
        Assert.Equal(status, (await client.GetAsync("charges")).Status);
    }
}
