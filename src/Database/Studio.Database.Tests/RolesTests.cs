using Npgsql;

namespace Studio.Database.Tests;

/// <summary>What the roles may do. Read from the catalog where possible, so a new object is covered without a new test.</summary>
public sealed class RolesTests(TestDatabase database)
{
    private const string OurSchemas = """
        select oid, nspname as name from pg_namespace
        where nspname not in ('pg_catalog', 'information_schema', 'pg_toast', 'public', 'extensions')
          and nspname !~ '^pg_(toast_)?temp_'
        """;

    [Fact]
    public async Task OwnersCannotSignInAndNobodyIsPowerful()
    {
        await using var admin = await database.OpenAsync("postgres");

        Assert.Equal(
            [
                "audit_owner",
                "auth_owner",
                "billing_owner",
                "crm_owner",
                "delivery_owner",
                "studio_billing login",
                "studio_crm login",
                "studio_delivery login",
                "studio_gateway login",
                "studio_migrator login",
            ],
            await admin.RowsAsync(
                """
                select concat_ws(' ', rolname, case when rolcanlogin then 'login' end) from pg_roles
                where rolname <> 'postgres' and rolname !~ '^pg_' order by rolname collate "C"
                """
            )
        );
        Assert.Empty(
            await admin.RowsAsync(
                """
                select rolname::text from pg_roles
                where rolname <> 'postgres' and rolname !~ '^pg_'
                  and (rolsuper or rolcreaterole or rolcreatedb or rolreplication or rolbypassrls)
                """
            )
        );
    }

    [Fact]
    public async Task OnlyTheMigrationsMayActAsOwners()
    {
        await using var admin = await database.OpenAsync("postgres");

        Assert.Equal(
            [
                "studio_migrator is audit_owner",
                "studio_migrator is auth_owner",
                "studio_migrator is billing_owner",
                "studio_migrator is crm_owner",
                "studio_migrator is delivery_owner",
            ],
            await admin.RowsAsync(
                """
                select member::regrole || ' is ' || roleid::regrole from pg_auth_members
                where member::regrole::text !~ '^pg_' order by 1
                """
            )
        );
    }

    [Fact]
    public async Task ServicesEnterOnlyOurDatabase()
    {
        await using var admin = await database.OpenAsync("postgres");

        Assert.Equal(
            ["studio studio_billing", "studio studio_crm", "studio studio_delivery", "studio studio_gateway"],
            await admin.RowsAsync(
                """
                select concat_ws(' ', d.datname, r.name,
                                 case when has_database_privilege(r.name, d.oid, 'temporary') then 'temporary' end)
                from pg_database d, unnest(array['studio_gateway', 'studio_crm', 'studio_delivery', 'studio_billing']) r (name)
                where d.datallowconn and has_database_privilege(r.name, d.oid, 'connect') order by 1
                """
            )
        );
    }

    [Fact]
    public async Task EachServiceEntersOnlyItsSchemas()
    {
        await using var admin = await database.OpenAsync("postgres");

        Assert.Equal(
            [
                "studio_billing: auth_internal, billing_app, billing_internal, crm_feed, delivery_feed",
                "studio_crm: auth_internal, crm_app",
                "studio_delivery: auth_internal, crm_feed, delivery_app, delivery_internal",
                "studio_gateway: auth_internal",
            ],
            await admin.RowsAsync(
                $"""
                select service || ': ' || string_agg(name, ', ' order by name)
                from unnest(array['studio_gateway', 'studio_crm', 'studio_delivery', 'studio_billing']) service, ({OurSchemas}) schemas
                where has_schema_privilege(service, schemas.oid, 'usage')
                group by service order by service
                """
            )
        );
        Assert.Empty(
            await admin.RowsAsync(
                $"""
                select service || ' can create in ' || name
                from unnest(array['studio_gateway', 'studio_crm', 'studio_delivery', 'studio_billing']) service,
                     ({OurSchemas} union all select oid, nspname from pg_namespace where nspname in ('public', 'extensions')) schemas
                where has_schema_privilege(service, schemas.oid, 'create')
                """
            )
        );
    }

    /// <summary>Otherwise it could be used with the rights of the caller, or pick up an object of the same name.</summary>
    [Fact]
    public async Task RoutinesOfServicesRunAsTheirOwnersWithAFixedPath()
    {
        await using var admin = await database.OpenAsync("postgres");

        Assert.Empty(
            await admin.RowsAsync(
                $"""
                select p.oid::regprocedure::text from pg_proc p join ({OurSchemas}) schemas on schemas.oid = p.pronamespace
                where not coalesce(p.proconfig, '{"{}"}') @> array['search_path=pg_catalog, pg_temp']
                   -- It reads only a setting.
                   or (not p.prosecdef and p.proname <> 'actor_id' and exists (
                       select from unnest(array['studio_gateway', 'studio_crm', 'studio_delivery', 'studio_billing']) service
                       where has_function_privilege(service, p.oid, 'execute')))
                """
            )
        );
    }

    [Fact]
    public async Task ServicesOnlyAskAboutTheSessionAndPermissions()
    {
        await using var admin = await database.OpenAsync("postgres");

        foreach (var service in (string[])["studio_crm", "studio_delivery", "studio_billing"])
        {
            Assert.Equal(
                ["actor_id", "has_permission", "session_find"],
                await admin.RowsAsync(
                    $"""
                    select proname::text from pg_proc
                    where pronamespace = 'auth_internal'::regnamespace and has_function_privilege('{service}', oid, 'execute')
                    order by proname
                    """
                )
            );
        }
    }

    /// <summary>
    /// The rights of objects that do not exist yet. In a public schema a new object is open to its service, and everywhere
    /// else it is closed until its own file opens it.
    /// </summary>
    [Theory]
    [InlineData("crm", "crm_owner", "")]
    [InlineData("crm_app", "crm_owner", "studio_crm")]
    [InlineData("crm_feed", "crm_owner", "")]
    [InlineData("delivery", "delivery_owner", "")]
    [InlineData("delivery_app", "delivery_owner", "studio_delivery")]
    [InlineData("delivery_feed", "delivery_owner", "")]
    [InlineData("delivery_internal", "delivery_owner", "")]
    [InlineData("billing", "billing_owner", "")]
    [InlineData("billing_app", "billing_owner", "studio_billing")]
    [InlineData("billing_internal", "billing_owner", "")]
    [InlineData("auth", "auth_owner", "")]
    [InlineData("auth_internal", "auth_owner", "")]
    [InlineData("audit", "audit_owner", "")]
    public async Task ANewObjectIsOpenOnlyInAPublicSchema(string schema, string owner, string openTo)
    {
        await using var migrator = await database.OpenAsync("studio_migrator");
        // Never committed, so other tests do not see it.
        await using var transaction = await migrator.BeginTransactionAsync(TestContext.Current.CancellationToken);
        await migrator.ExecuteAsync(
            $"""
            set local role {owner};
            create view {schema}.new_view as select 1 as id;
            create function {schema}.new_function() returns integer language sql return 1;
            """
        );

        const string services =
            "unnest(array['public', 'studio_gateway', 'studio_crm', 'studio_delivery', 'studio_billing']) service";
        Assert.Equal(
            openTo,
            string.Join(
                ", ",
                await migrator.RowsAsync(
                    $"select service from {services} where has_table_privilege(service, '{schema}.new_view', 'select')"
                )
            )
        );
        Assert.Equal(
            openTo,
            string.Join(
                ", ",
                await migrator.RowsAsync(
                    $"select service from {services} where has_function_privilege(service, '{schema}.new_function()', 'execute')"
                )
            )
        );
    }

    /// <summary>Asked from their connections, because this is what the services get.</summary>
    [Theory]
    [InlineData("studio_gateway")]
    [InlineData("studio_crm")]
    [InlineData("studio_delivery")]
    [InlineData("studio_billing")]
    public async Task AServiceHasItsLimitsAndCreatesNothing(string service)
    {
        await using var connection = await database.OpenAsync(service);

        Assert.Equal(
            ["statement 10s, lock 2s, idle 10s"],
            await connection.RowsAsync(
                """
                select format('statement %s, lock %s, idle %s', current_setting('statement_timeout'),
                              current_setting('lock_timeout'), current_setting('idle_in_transaction_session_timeout'))
                """
            )
        );
        await AssertDeniedAsync(connection, "create schema x");
        await AssertDeniedAsync(connection, "create table public.x (id int)");
        await AssertDeniedAsync(connection, "create temporary table x (id int)");
        await AssertDeniedAsync(connection, "select from public.databasechangelog");
        await AssertDeniedAsync(connection, "set role crm_owner");
    }

    private static async Task AssertDeniedAsync(NpgsqlConnection connection, string sql)
    {
        var error = await Assert.ThrowsAsync<PostgresException>(() => connection.ExecuteAsync(sql));
        Assert.True(error.SqlState == PostgresErrorCodes.InsufficientPrivilege, $"{sql}: {error.Message}");
    }
}
