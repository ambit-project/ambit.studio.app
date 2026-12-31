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

    public Task<Guid> AddCompanyAsync(string? name = null) =>
        Crm.CreateAsync("crm_app.company_create", new { name = name ?? $"Company {Guid.NewGuid()}" });

    public async Task<Guid> AddLeadAsync(Guid? company = null, decimal value = 1000, string currency = "PLN") =>
        await Crm.CreateAsync(
            "crm_app.lead_create",
            new
            {
                company_id = company ?? await AddCompanyAsync(),
                title = "A new page",
                estimated_value = value,
                currency_code = currency,
            }
        );

    public Task<long> VersionAsync(string view, Guid id) =>
        Crm.OneAsync<long>($"select row_version from crm_app.{view} where id = @id", new { id });

    public async Task WinAsync(Guid lead) =>
        await Crm.ChangeAsync("crm_app.lead_win", new { id = lead, row_version = await VersionAsync("leads", lead) });

    public Task<string> StageAsync(Guid lead) =>
        Crm.OneAsync<string>("select stage from crm_app.leads where id = @lead", new { lead });

    public async Task CompleteAsync(Guid activity, Dictionary<string, object?>? more = null) =>
        await Crm.ChangeAsync(
            "crm_app.activity_complete",
            new Dictionary<string, object?>(more ?? [])
            {
                ["id"] = activity,
                ["row_version"] = await VersionAsync("activities", activity),
            }
        );

    public Task<Guid> LogAsync(string kind, Dictionary<string, object?>? more = null) =>
        Crm.CreateAsync("crm_app.action_log", new Dictionary<string, object?>(more ?? []) { ["kind"] = kind });

    public Task<Guid> PlanAsync(DateTime start, Dictionary<string, object?>? more = null, string kind = "meeting") =>
        Crm.CreateAsync(
            "crm_app.activity_create",
            new Dictionary<string, object?>(more ?? [])
            {
                ["kind"] = kind,
                ["title"] = "Meeting",
                ["starts_at"] = start,
            }
        );
}
