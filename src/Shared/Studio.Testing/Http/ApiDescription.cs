using Studio.Testing.Database;

namespace Studio.Testing.Http;

/// <summary>
/// The front end is generated from files in the repository, so a change of the API is visible in a review, and nothing gets
/// into the API by mistake. Write the files again with UPDATE_API=1 dotnet test.
/// </summary>
public static class ApiDescription
{
    public static async Task AssertUpToDateAsync(Service service, string name)
    {
        using var client = service.CreateClient();
        var description = await client.GetStringAsync($"/openapi/{name}.json", TestContext.Current.CancellationToken);
        description = description.ReplaceLineEndings("\n").TrimEnd() + "\n";

        var file = $"{RepositoryFiles.Root}/web/openapi/{name}.json";
        if (Environment.GetEnvironmentVariable("UPDATE_API") == "1")
        {
            await File.WriteAllTextAsync(file, description, TestContext.Current.CancellationToken);
        }

        Assert.Equal(await File.ReadAllTextAsync(file, TestContext.Current.CancellationToken), description);
    }
}
