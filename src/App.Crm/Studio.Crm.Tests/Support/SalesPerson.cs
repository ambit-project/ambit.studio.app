using System.Security.Cryptography;
using Npgsql;

namespace Studio.Crm.Tests.Support;

/// <summary>Somebody who works in the CRM through the role of its service, so with no rights to the tables.</summary>
internal sealed class SalesPerson(Person person, NpgsqlConnection connection) : IAsyncDisposable
{
    public Person Person => person;
    public Guid Id => person.Id;
    public NpgsqlConnection Crm => connection;

    public static async Task<SalesPerson> StartAsync(TestDatabase database, string role = "sales")
    {
        var person = await database.AddPersonAsync([role]);
        var connection = await database.OpenAsync("app");
        await connection.ActAsAsync(person.Id);
        return new SalesPerson(person, connection);
    }

    public ValueTask DisposeAsync() => connection.DisposeAsync();

    /// <summary>A correct one that no other test has.</summary>
    public static string NewTaxId()
    {
        int[] weights = [6, 5, 7, 2, 3, 4, 5, 6, 7];
        while (true)
        {
            var digits = Enumerable.Range(0, 9).Select(_ => RandomNumberGenerator.GetInt32(10)).ToArray();
            var check = digits.Zip(weights, (digit, weight) => digit * weight).Sum() % 11;
            if (check < 10)
            {
                return string.Concat(digits) + check;
            }
        }
    }

    public async Task<Guid> AddCompanyAsync(string? name = null) =>
        (Guid)
            (
                await Crm.CallAsync(
                    "crm_app.company_create",
                    ("name", name ?? $"Company {Guid.NewGuid()}"),
                    ("id", null)
                )
            )["p_id"]!;

    public async Task<Guid> AddLeadAsync(Guid? company = null, decimal value = 1000, string currency = "PLN") =>
        (Guid)
            (
                await Crm.CallAsync(
                    "crm_app.lead_create",
                    ("company_id", company ?? await AddCompanyAsync()),
                    ("title", "A new page"),
                    ("estimated_value", value),
                    ("id", null),
                    ("currency_code", currency)
                )
            )["p_id"]!;

    public async Task<long> VersionAsync(string view, Guid id) =>
        long.Parse(
            await Crm.OneAsync($"select row_version::text from crm_app.{view} where id = '{id}'"),
            System.Globalization.CultureInfo.InvariantCulture
        );

    public async Task WinAsync(Guid lead) =>
        await Crm.CallAsync("crm_app.lead_win", ("id", lead), ("row_version", await VersionAsync("leads", lead)));

    public Task<string> StageAsync(Guid lead) => Crm.OneAsync($"select stage from crm_app.leads where id = '{lead}'");

    public async Task CompleteAsync(Guid activity, params (string Name, object? Value)[] more) =>
        await Crm.CallAsync(
            "crm_app.activity_complete",
            [("id", activity), ("row_version", await VersionAsync("activities", activity)), .. more]
        );

    public async Task<Guid> LogAsync(string kind, params (string Name, object? Value)[] more) =>
        (Guid)(await Crm.CallAsync("crm_app.action_log", [("kind", kind), ("id", null), .. more]))["p_id"]!;

    public async Task<Guid> PlanAsync(DateTime start, params (string Name, object? Value)[] more) =>
        (Guid)
            (
                await Crm.CallAsync(
                    "crm_app.activity_create",
                    [
                        .. more.Any(argument => argument.Name == "kind") ? [] : new[] { ("kind", (object?)"meeting") },
                        ("title", "Meeting"),
                        ("starts_at", start),
                        ("id", null),
                        .. more,
                    ]
                )
            )["p_id"]!;
}
