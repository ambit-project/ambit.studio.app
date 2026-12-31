using Npgsql;

namespace Studio.Delivery.Tests.Support;

/// <summary>Somebody who works on projects through the role of the service, so with no rights to the tables.</summary>
internal sealed class ProjectPerson(Person person, NpgsqlConnection connection) : IAsyncDisposable
{
    public Guid Id => person.Id;
    public NpgsqlConnection Delivery => connection;

    public static async Task<ProjectPerson> StartAsync(TestDatabase database, string role = "delivery")
    {
        var person = await database.AddPersonAsync([role]);
        var connection = await database.OpenAsync("app");
        await connection.ActAsAsync(person.Id);
        return new ProjectPerson(person, connection);
    }

    public ValueTask DisposeAsync() => connection.DisposeAsync();

    /// <summary>As the copy from the CRM does it.</summary>
    public async Task<Guid> AddClientAsync(string? name = null, bool isActive = true)
    {
        var id = Guid.CreateVersion7();
        await ApplyAsync(id, 1, name ?? $"Client {id}", isActive);
        return id;
    }

    public Task ApplyAsync(Guid client, int version, string name, bool isActive = true) =>
        Delivery.ExecuteAsync(
            "call delivery_internal.client_apply(@client, @version, @name, @isActive)",
            new
            {
                client,
                version,
                name,
                isActive,
            }
        );

    public async Task<Guid> AddProjectAsync(Guid? client = null, Dictionary<string, object?>? more = null) =>
        await Delivery.CreateAsync(
            "delivery_app.project_create",
            new Dictionary<string, object?>(more ?? [])
            {
                ["client_id"] = client ?? await AddClientAsync(),
                ["name"] = "A new page",
            }
        );

    public Task<long> VersionAsync(string view, Guid id) =>
        Delivery.OneAsync<long>($"select row_version from delivery_app.{view} where id = @id", new { id });

    public async Task MoveAsync(Guid project, params string[] statuses)
    {
        foreach (var status in statuses)
        {
            await Delivery.ChangeAsync("delivery_app.project_change_status", await MoveOfAsync(project, status));
        }
    }

    public async Task AssertMoveRefusedAsync(string code, Guid project, string status) =>
        await Delivery.AssertCallRefusedAsync(
            code,
            null,
            "delivery_app.project_change_status",
            await MoveOfAsync(project, status)
        );

    public Task<string> StatusAsync(string view, Guid id) =>
        Delivery.OneAsync<string>($"select status from delivery_app.{view} where id = @id", new { id });

    public Task<Guid> AddWorkAsync(Guid project) =>
        AddServiceAsync(
            project,
            new()
            {
                ["kind"] = "software",
                ["name"] = "Pages",
                ["net_price"] = 1000m,
                ["billing"] = "one_time",
            }
        );

    public Task<Guid> AddDomainAsync(Guid project, DateOnly renewsOn, string billing = "yearly") =>
        AddServiceAsync(
            project,
            new()
            {
                ["kind"] = "domain",
                ["name"] = "Domain",
                ["net_price"] = 50m,
                ["billing"] = billing,
                ["domain_name"] = "example.com",
                ["renews_on"] = renewsOn,
            }
        );

    public async Task EndAsync(string verb, Guid service) =>
        await Delivery.CallAsync(
            $"delivery_app.service_{verb}",
            new { id = service, row_version = await VersionAsync("project_services", service) }
        );

    /// <summary>What the client of the project has to pay for, the oldest first.</summary>
    public Task<List<string>> ChargesAsync(Guid project) =>
        Delivery.RowsAsync<string>(
            """
            select concat_ws(' ', name, trim_scale(net_price), currency_code, period_from, period_to)
            from delivery_app.charges where project_id = @project order by id
            """,
            new { project }
        );

    public Task<Guid> AddServiceAsync(Guid project, Dictionary<string, object?> fields) =>
        Delivery.CreateAsync(
            "delivery_app.service_add",
            new Dictionary<string, object?>(fields) { ["project_id"] = project }
        );

    private async Task<object> MoveOfAsync(Guid project, string status) =>
        new
        {
            id = project,
            status,
            row_version = await VersionAsync("projects", project),
        };
}
