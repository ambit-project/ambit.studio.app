using System.Globalization;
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
    public async Task<DateOnly> TodayAsync() =>
        DateOnly.Parse(
            await Db.OneAsync("select (now() at time zone 'Europe/Warsaw')::date::text"),
            CultureInfo.InvariantCulture
        );

    /// <summary>A post for LinkedIn that is due today, with some of the fields replaced.</summary>
    public async Task<(string Name, object? Value)[]> PostAsync(params (string Name, object? Value)[] changes)
    {
        (string Name, object? Value)[] fields =
        [
            ("kind", "social_post"),
            ("channel", "linkedin"),
            ("title", "Acme moves to the cloud"),
            ("due_on", await TodayAsync()),
        ];
        return [.. fields.ExceptBy(changes.Select(change => change.Name), field => field.Name), .. changes];
    }

    public async Task<Guid> OrderAsync(params (string Name, object? Value)[] changes) =>
        (Guid)
            (await Db.CallAsync("marketing_app.request_create", [("id", null), .. await PostAsync(changes)]))["p_id"]!;

    /// <summary>With the version that is there now.</summary>
    public async Task<(string Name, object? Value)[]> KeyAsync(Guid request) =>
        [("id", request), ("row_version", await VersionAsync(request))];

    public async Task<long> VersionAsync(Guid request) =>
        long.Parse(
            await Db.OneAsync($"select row_version::text from marketing_app.requests where id = '{request}'"),
            CultureInfo.InvariantCulture
        );

    /// <summary>A step such as take, with its own arguments. The version that comes back has to be the present one.</summary>
    public async Task DoAsync(string step, Guid request, params (string Name, object? Value)[] more)
    {
        var answer = await Db.CallAsync($"marketing_app.request_{step}", [.. await KeyAsync(request), .. more]);
        Assert.Equal(await VersionAsync(request), answer["p_row_version"]);
    }

    public async Task AssertRefusedAsync(
        string code,
        string? column,
        string step,
        Guid request,
        params (string Name, object? Value)[] more
    ) =>
        await Db.AssertCallRefusedAsync(
            code,
            column,
            $"marketing_app.request_{step}",
            [.. await KeyAsync(request), .. more]
        );

    public Task<string> StatusAsync(Guid request) =>
        Db.OneAsync($"select status from marketing_app.requests where id = '{request}'");
}
