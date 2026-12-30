namespace Studio.Gateway.Tests.Http;

public sealed class ApiDescriptionTests(TestDatabase database)
{
    /// <summary>
    /// The front end is generated from this file, so a change of the API is visible in a review. Write it again with
    /// UPDATE_API=1 dotnet test.
    /// </summary>
    [Fact]
    public async Task TheDescriptionOfTheGatewayIsUpToDate()
    {
        await using var gateway = Service.Start<Program>(database);
        using var client = gateway.CreateClient();
        var description = await client.GetStringAsync("/openapi/gateway.json", TestContext.Current.CancellationToken);
        description = description.ReplaceLineEndings("\n").TrimEnd() + "\n";

        var file = $"{RepositoryFiles.Root}/web/openapi/gateway.json";
        if (Environment.GetEnvironmentVariable("UPDATE_API") == "1")
        {
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            await File.WriteAllTextAsync(file, description, TestContext.Current.CancellationToken);
        }

        Assert.Equal(await File.ReadAllTextAsync(file, TestContext.Current.CancellationToken), description);
    }
}
