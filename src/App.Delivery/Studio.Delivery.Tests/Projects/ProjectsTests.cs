namespace Studio.Delivery.Tests.Projects;

public sealed class ProjectsTests(TestDatabase database) : IAsyncLifetime
{
    private ProjectPerson _tomek = null!;

    public async ValueTask InitializeAsync() => _tomek = await ProjectPerson.StartAsync(database);

    public ValueTask DisposeAsync() => _tomek.DisposeAsync();

    [Fact]
    public async Task ANewProjectIsPlannedAndLedByWhoAddsIt()
    {
        var client = await _tomek.AddClientAsync("Oak");
        var project = await _tomek.AddProjectAsync(client);

        Assert.Equal(
            $"A new page, Oak, {_tomek.Id}, planned",
            await _tomek.Delivery.OneAsync<string>(
                "select concat_ws(', ', name, client_name, manager_id, status) from delivery_app.projects where id = @project",
                new { project }
            )
        );
        Assert.Equal(
            $"-planned {_tomek.Id}",
            await _tomek.Delivery.OneAsync<string>(
                """
                select coalesce(from_status, '') || '-' || to_status || ' ' || actor_id
                from delivery_app.project_status_history where project_id = @project
                """,
                new { project }
            )
        );
    }

    [Fact]
    public async Task AProjectNeedsAnActiveClient()
    {
        var former = await _tomek.AddClientAsync(isActive: false);

        foreach (var client in (Guid[])[former, Guid.NewGuid()])
        {
            await _tomek.Delivery.AssertCallRefusedAsync(
                "U1041",
                "client_id",
                "delivery_app.project_create",
                new { client_id = client, name = "A new page" },
                "id"
            );
        }
        // Looking for a client does not offer what would be refused.
        Assert.Empty(
            await _tomek.Delivery.RowsAsync<string>(
                "select name from delivery_app.clients_search(@former::text) union all select name from delivery_app.clients_search('100%')",
                new { former }
            )
        );
    }

    [Theory]
    [InlineData("U1001", "name", "name", " ")]
    [InlineData("U1042", "manager_id", "manager_id", "sales")]
    [InlineData("U1031", "ends_on", "ends_on", "2027-01-31")]
    public async Task AWrongFieldIsNamed(string code, string column, string field, string value)
    {
        var sales = await database.AddPersonAsync(["sales"]);
        object typed = field switch
        {
            "manager_id" => sales.Id,
            "ends_on" => DateOnly.Parse(value, System.Globalization.CultureInfo.InvariantCulture),
            _ => value,
        };
        var arguments = new Dictionary<string, object?>
        {
            ["client_id"] = await _tomek.AddClientAsync(),
            ["name"] = "A new page",
            ["starts_on"] = new DateOnly(2027, 2, 1),
            [field] = typed,
        };

        await _tomek.Delivery.AssertCallRefusedAsync(code, column, "delivery_app.project_create", arguments, "id");
    }

    [Fact]
    public async Task AChangeNeedsTheLastVersionAndLeavesAHistory()
    {
        var project = await _tomek.AddProjectAsync();
        var seen = await _tomek.VersionAsync("projects", project);
        await UpdateAsync("Shop", seen);
        // The same again changes nothing.
        await UpdateAsync("Shop", await _tomek.VersionAsync("projects", project));

        await _tomek.Delivery.AssertCallRefusedAsync(
            "U1901",
            null,
            "delivery_app.project_update",
            Fields("Late", seen)
        );
        Assert.Equal(
            """{"name": "A new page"} -> {"name": "Shop"}""",
            await _tomek.Delivery.OneAsync<string>(
                "select concat_ws(' -> ', before, after) from delivery_app.project_changes where project_id = @project and before <> '{}'",
                new { project }
            )
        );

        Task UpdateAsync(string name, long version) =>
            _tomek.Delivery.ChangeAsync("delivery_app.project_update", Fields(name, version));

        object Fields(string name, long version) =>
            new
            {
                id = project,
                name,
                manager_id = _tomek.Id,
                row_version = version,
            };
    }

    /// <summary>In Poland it is already the next year.</summary>
    [Fact]
    public async Task CodesGoOneByOneInEachYear()
    {
        await using var admin = await database.OpenAsync("postgres");
        await using var transaction = await admin.BeginTransactionAsync(TestContext.Current.CancellationToken);

        Assert.Equal("P-2097-001", await CodeAsync("2096-12-31 23:30+00"));
        Assert.Equal("P-2097-002", await CodeAsync("2097-05-01"));
        Assert.Equal("P-2098-001", await CodeAsync("2098-05-01"));
        await admin.ExecuteAsync("update delivery.project_numbers set last_number = 999 where year = 2098");
        Assert.Equal("P-2098-1000", await CodeAsync("2098-05-01"));

        Task<string> CodeAsync(string at) =>
            admin.OneAsync<string>("select delivery.next_project_code(@at::timestamptz)", new { at });
    }

    [Fact]
    public async Task TheListAndItsCountFindTheSame()
    {
        var name = $"Client {Guid.NewGuid()}";
        var client = await _tomek.AddClientAsync(name);
        await _tomek.AddProjectAsync(client);
        await _tomek.MoveAsync(await _tomek.AddProjectAsync(client), "active");

        Assert.Equal(2, await CountAsync("p_q => @part", new { part = name[7..] }));
        Assert.Equal(1, await CountAsync("p_client_id => @client, p_status => 'active'", new { client }));
        Assert.Equal(2, await CountAsync("p_manager_id => @tomek", new { tomek = _tomek.Id }));

        await _tomek.MoveAsync(await _tomek.AddProjectAsync(client), "cancelled");
        foreach (var (isOpen, expected) in ((bool, int)[])[(true, 2), (false, 1)])
        {
            Assert.Equal(
                expected,
                await CountAsync("p_client_id => @client, p_is_open => @isOpen", new { client, isOpen })
            );
            Assert.Equal(
                expected,
                await _tomek.Delivery.OneAsync<long>(
                    "select count(*) from delivery_app.projects where client_id = @client and is_open = @isOpen",
                    new { client, isOpen }
                )
            );
        }

        Task<long> CountAsync(string filter, object? arguments = null) =>
            _tomek.Delivery.OneAsync<long>($"select total from delivery_app.projects_count({filter})", arguments);
    }
}
