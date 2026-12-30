using System.Net;
using Microsoft.Extensions.Options;

namespace Studio.SystemTests;

public sealed class HealthTests(TestDatabase database)
{
    public static TheoryData<string> Services => [Programs.Gateway, Programs.Crm, Programs.Delivery, Programs.Billing];

    [Theory]
    [MemberData(nameof(Services))]
    public async Task ReadyWhenTheDatabaseAnswers(string role)
    {
        await using var service = Programs.Start(role, database);
        using var client = service.CreateClient();

        Assert.Equal((HttpStatusCode.OK, "Healthy"), await AskAsync(client, "/health/live"));
        Assert.Equal((HttpStatusCode.OK, "Healthy"), await AskAsync(client, "/health/ready"));

        await using var admin = await database.OpenAsync("postgres");
        Assert.Contains(
            role,
            await admin.RowsAsync("select usename::text from pg_stat_activity where usename = application_name")
        );
    }

    [Theory]
    [MemberData(nameof(Services))]
    public async Task AliveButNotReadyWhenTheDatabaseRefuses(string role)
    {
        await using var service = Programs.Start(role, database, password: "wrong");
        using var client = service.CreateClient();

        Assert.Equal((HttpStatusCode.OK, "Healthy"), await AskAsync(client, "/health/live"));
        Assert.Equal((HttpStatusCode.ServiceUnavailable, "Unhealthy"), await AskAsync(client, "/health/ready"));
    }

    [Theory]
    [MemberData(nameof(Services))]
    public async Task DoesNotStartWithoutAPassword(string role)
    {
        await using var service = Programs.Start(role, database, password: "");

        Assert.Throws<OptionsValidationException>(service.CreateClient);
    }

    private static async Task<(HttpStatusCode, string)> AskAsync(HttpClient client, string path)
    {
        using var answer = await client.GetAsync(path, TestContext.Current.CancellationToken);
        return (answer.StatusCode, await answer.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }
}
