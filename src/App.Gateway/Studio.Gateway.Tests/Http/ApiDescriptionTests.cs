namespace Studio.Gateway.Tests.Http;

public sealed class ApiDescriptionTests(TestDatabase database)
{
    /// <summary>It also shows that the contracts of the modules are right, because a wrong one would stop the gateway.</summary>
    [Theory]
    [InlineData("gateway")]
    [InlineData("marketing")]
    [InlineData("audit")]
    public async Task TheDescriptionIsUpToDate(string name)
    {
        await using var gateway = Service.Start<Program>(database);
        await ApiDescription.AssertUpToDateAsync(gateway, name);
    }
}
