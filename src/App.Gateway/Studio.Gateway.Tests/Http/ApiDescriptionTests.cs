namespace Studio.Gateway.Tests.Http;

public sealed class ApiDescriptionTests(TestDatabase database)
{
    [Fact]
    public async Task TheDescriptionOfTheGatewayIsUpToDate()
    {
        await using var gateway = Service.Start<Program>(database);
        await ApiDescription.AssertUpToDateAsync(gateway, "gateway");
    }
}
