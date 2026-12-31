using Npgsql;

namespace Studio.Database.Tests;

/// <summary>What an administrator sees of the history, with the role of the services.</summary>
public sealed class AuditTests(TestDatabase database) : IAsyncLifetime
{
    private const string Kinds = "select kind from audit_app.changes where row_id = @id order by id";

    private Person _anna = null!;
    private Person _adam = null!;
    private NpgsqlConnection _sales = null!;
    private NpgsqlConnection _audit = null!;

    public async ValueTask InitializeAsync()
    {
        _anna = await database.AddPersonAsync(["sales"]);
        _adam = await database.AddPersonAsync(["admin"]);
        _sales = await OpenAsync(_anna);
        _audit = await OpenAsync(_adam);
    }

    public async ValueTask DisposeAsync()
    {
        await _sales.DisposeAsync();
        await _audit.DisposeAsync();
    }

    [Fact]
    public async Task AnOperationHasEverythingThatWasChangedTogether()
    {
        var company = await _sales.CreateAsync("crm_app.company_create", new { name = "Oak" });
        var lead = await _sales.CreateAsync(
            "crm_app.lead_create",
            new
            {
                company_id = company,
                title = "A shop",
                estimated_value = 10m,
            }
        );
        await _sales.ChangeAsync(
            "crm_app.lead_win",
            new { id = lead, row_version = await VersionAsync("leads", lead) }
        );
        // The same person, right after.
        await _sales.ChangeAsync(
            "crm_app.lead_reopen",
            new { id = lead, row_version = await VersionAsync("leads", lead) }
        );

        var won = await _audit.OneAsync<long>(
            "select id from audit_app.changes where row_id = @lead and after ->> 'stage' = 'won'",
            new { lead }
        );
        Assert.Equal(
            [$"crm.companies {company} changed 2", $"crm.leads {lead} changed 2"],
            await _audit.RowsAsync<string>(
                """
                select concat_ws(' ', table_schema || '.' || table_name, row_id, kind, total)
                from audit_app.operation(@won) order by table_name
                """,
                new { won }
            )
        );
    }

    [Fact]
    public async Task ALongOperationComesInParts()
    {
        await using (var transaction = await _sales.BeginTransactionAsync(TestContext.Current.CancellationToken))
        {
            for (var i = 0; i < 120; i++)
            {
                await _sales.CreateAsync("crm_app.company_create", new { name = $"Oak {i}" });
            }
            await transaction.CommitAsync(TestContext.Current.CancellationToken);
        }
        var one = await _audit.OneAsync<long>(
            "select max(id) from audit_app.changes where actor_id = @anna",
            new { anna = _anna.Id }
        );

        var first = await PartAsync(0);
        var second = await PartAsync(first[^1]);

        Assert.Equal((100, 20), (first.Count, second.Count));
        Assert.Equal(120, first.Concat(second).Distinct().Count());
        Assert.Empty(await PartAsync(second[^1]));
        Assert.Equal(
            [120L],
            await _audit.RowsAsync<long>("select distinct total from audit_app.operation(@one)", new { one })
        );

        Task<List<long>> PartAsync(long after) =>
            _audit.RowsAsync<long>("select id from audit_app.operation(@one, @after)", new { one, after });
    }

    [Fact]
    public async Task ARemovedRecordKeepsItsHistoryAndItsName()
    {
        var company = await _sales.CreateAsync("crm_app.company_create", new { name = "Oak" });
        var id = await _sales.CreateAsync("crm_app.contact_create", new { company_id = company, name = "Jan" });
        await _sales.ChangeAsync(
            "crm_app.contact_update",
            new
            {
                id,
                name = "Jan",
                phone = "123",
                row_version = await VersionAsync("contacts", id),
            }
        );
        await _sales.CallAsync("crm_app.contact_delete", new { id, row_version = await VersionAsync("contacts", id) });

        Assert.Equal(["added", "changed", "removed"], await _audit.RowsAsync<string>(Kinds, new { id }));
        Assert.Equal(
            ["Jan", "-", "Jan"],
            await _audit.RowsAsync<string>(
                "select coalesce(record_name, '-') from audit_app.changes where row_id = @id order by id",
                new { id }
            )
        );
    }

    /// <summary>All services have the same role, so its rights alone would stop nobody.</summary>
    [Theory]
    [InlineData("sales")]
    [InlineData("sales_manager")]
    [InlineData("delivery")]
    [InlineData("accountant")]
    [InlineData("marketing")]
    public async Task WithoutThePermissionThereIsNothing(string role)
    {
        await using var other = await OpenAsync(await database.AddPersonAsync([role]));
        var change = await _audit.OneAsync<long>("select max(id) from audit_app.changes");

        Assert.Equal("0 0 0 0", await SeenAsync(other));
        Assert.DoesNotContain("0", (await SeenAsync(_audit)).Split(' '));

        Task<string> SeenAsync(NpgsqlConnection connection) =>
            connection.OneAsync<string>(
                """
                select concat_ws(' ', (select count(*) from audit_app.changes), (select count(*) from audit_app.people),
                                 (select count(*) from audit_app.operation(@change)), (select total from audit_app.changes_count()))
                """,
                new { change }
            );
    }

    [Fact]
    public async Task NobodyWithoutAPersonSeesAnything()
    {
        await using var nobody = await database.OpenAsync("app");
        Assert.Equal(0, await nobody.OneAsync<long>("select count(*) from audit_app.changes"));
    }

    [Fact]
    public async Task TheListAndItsCountFindTheSame()
    {
        await _sales.CreateAsync("crm_app.company_create", new { name = "Oak" });
        var id = await _sales.CreateAsync("crm_app.company_create", new { name = "Elm" });
        await _sales.ChangeAsync(
            "crm_app.company_update",
            new
            {
                id,
                name = "Elm 2",
                country_code = "PL",
                row_version = await VersionAsync("companies", id),
            }
        );
        var sought = new { anna = _anna.Id, id };

        await AssertFoundAsync(3, "true");
        await AssertFoundAsync(2, "kind = 'added'", "p_kind => 'added'");
        await AssertFoundAsync(2, "row_id = @id", "p_row_id => @id");
        await AssertFoundAsync(1, "row_id = @id and kind = 'changed'", "p_row_id => @id, p_kind => 'changed'");
        await AssertFoundAsync(3, "table_name = 'companies'", "p_table_name => 'companies'");
        await AssertFoundAsync(0, "table_name = 'leads'", "p_table_name => 'leads'");
        await AssertFoundAsync(3, "changed_at >= current_date - 1", "p_changed_at_from => current_date - 1");
        await AssertFoundAsync(0, "changed_at < current_date - 1", "p_changed_at_to => current_date - 1");

        async Task AssertFoundAsync(int expected, string where, string? argument = null)
        {
            Assert.Equal(
                expected,
                await _audit.OneAsync<long>(
                    $"select count(*) from audit_app.changes where actor_id = @anna and table_schema = 'crm' and {where}",
                    sought
                )
            );
            var arguments = argument is null ? "" : $", {argument}";
            Assert.Equal(
                expected,
                await _audit.OneAsync<long>(
                    $"select total from audit_app.changes_count(p_actor_id => @anna, p_table_schema => 'crm'{arguments})",
                    sought
                )
            );
        }
    }

    private async Task<NpgsqlConnection> OpenAsync(Person person)
    {
        var connection = await database.OpenAsync("app");
        await connection.ActAsAsync(person.Id);
        return connection;
    }

    private Task<long> VersionAsync(string view, Guid id) =>
        _sales.OneAsync<long>($"select row_version from crm_app.{view} where id = @id", new { id });
}
