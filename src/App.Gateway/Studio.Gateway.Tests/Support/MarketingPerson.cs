using Npgsql;

namespace Studio.Gateway.Tests.Support;

/// <summary>Somebody who orders or makes marketing, through the role of the services, so with no rights to the tables.</summary>
internal sealed class MarketingPerson(Person person, NpgsqlConnection connection) : IAsyncDisposable
{
    public Guid Id => person.Id;
    public NpgsqlConnection Db => connection;

    public static async Task<MarketingPerson> StartAsync(TestDatabase database, params string[] roles)
    {
        var person = await database.AddPersonAsync(roles);
        return new MarketingPerson(person, await database.OpenGatewayAsync(person));
    }

    public ValueTask DisposeAsync() => connection.DisposeAsync();

    /// <summary>In Poland.</summary>
    public Task<DateOnly> TodayAsync() => Db.OneAsync<DateOnly>("select (now() at time zone 'Europe/Warsaw')::date");

    /// <summary>A post for LinkedIn that is due today, with some of the fields replaced.</summary>
    public async Task<Dictionary<string, object?>> PostAsync(Dictionary<string, object?>? changes = null)
    {
        var fields = new Dictionary<string, object?>
        {
            ["kind"] = "social_post",
            ["channel"] = "linkedin",
            ["title"] = "Acme moves to the cloud",
            ["due_on"] = await TodayAsync(),
        };
        foreach (var (name, value) in changes ?? [])
        {
            fields[name] = value;
        }
        return fields;
    }

    public async Task<Guid> OrderAsync(Dictionary<string, object?>? changes = null) =>
        await Db.CreateAsync("marketing_app.request_create", await PostAsync(changes));

    public Task<long> VersionAsync(Guid request) =>
        Db.OneAsync<long>("select row_version from marketing_app.requests where id = @request", new { request });

    /// <summary>A request ordered by somebody else, in this state. Except for a new one, this person has taken it.</summary>
    public async Task<Guid> WorkAsync(MarketingPerson orderer, string state = "in_progress")
    {
        var request = await orderer.OrderAsync();
        if (state == "new")
        {
            return request;
        }
        await DoAsync("take", request);
        if (state is "in_review" or "done")
        {
            await DoAsync("submit", request, new() { ["result"] = "Text" });
        }
        if (state is "done")
        {
            await orderer.DoAsync("accept", request);
        }
        if (state is "cancelled")
        {
            await orderer.DoAsync("cancel", request);
        }
        return request;
    }

    /// <summary>A step such as take, with its own arguments. The version that comes back has to be the present one.</summary>
    public async Task DoAsync(string step, Guid request, Dictionary<string, object?>? more = null)
    {
        var version = await Db.ChangeAsync($"marketing_app.request_{step}", await WithKeyAsync(request, more));
        Assert.Equal(await VersionAsync(request), version);
    }

    public async Task AssertRefusedAsync(
        string code,
        string? column,
        string step,
        Guid request,
        Dictionary<string, object?>? more = null
    ) =>
        await Db.AssertCallRefusedAsync(
            code,
            column,
            $"marketing_app.request_{step}",
            await WithKeyAsync(request, more)
        );

    public Task<string> StatusAsync(Guid request) =>
        Db.OneAsync<string>("select status from marketing_app.requests where id = @request", new { request });

    private async Task<Dictionary<string, object?>> WithKeyAsync(Guid request, Dictionary<string, object?>? more) =>
        new(more ?? []) { ["id"] = request, ["row_version"] = await VersionAsync(request) };
}
