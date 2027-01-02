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
    public async Task ThereAreThreeRolesAndNobodyIsPowerful()
    {
        await using var admin = await database.OpenAsync("postgres");

        Assert.Equal(
            ["app login", "app_migrator login", "app_owner"],
            await admin.RowsAsync<string>(
                """
                select concat_ws(' ', rolname, case when rolcanlogin then 'login' end) from pg_roles
                where rolname <> 'postgres' and rolname !~ '^pg_' order by rolname collate "C"
                """
            )
        );
        Assert.Empty(
            await admin.RowsAsync<string>(
                """
                select rolname::text from pg_roles
                where rolname <> 'postgres' and rolname !~ '^pg_'
                  and (rolsuper or rolcreaterole or rolcreatedb or rolreplication
                       -- A backup needs all rows, and the migrations make it.
                       or rolbypassrls and rolname <> 'app_migrator')
                """
            )
        );
    }

    [Fact]
    public async Task OnlyTheMigrationsMayActAsTheOwner()
    {
        await using var admin = await database.OpenAsync("postgres");

        Assert.Equal(
            // The last two are for restoring a backup, which first ends the connections of others.
            [
                "app_migrator is app_owner",
                "app_migrator is pg_signal_autovacuum_worker",
                "app_migrator is pg_signal_backend",
            ],
            await admin.RowsAsync<string>(
                """
                select member::regrole || ' is ' || roleid::regrole from pg_auth_members
                where member::regrole::text !~ '^pg_' order by 1
                """
            )
        );
    }

    /// <summary>A file without "set local role" would leave its object to the role of the migrations.</summary>
    [Fact]
    public async Task EverythingBelongsToTheOwner()
    {
        await using var admin = await database.OpenAsync("postgres");

        Assert.Empty(
            await admin.RowsAsync<string>(
                $"""
                with schemas as ({OurSchemas}), objects as (
                    select n.nspname::text as name, n.nspowner as owner from pg_namespace n join schemas s on s.oid = n.oid
                    union all
                    select c.oid::regclass::text, c.relowner from pg_class c join schemas s on s.oid = c.relnamespace
                    union all
                    select p.oid::regprocedure::text, p.proowner from pg_proc p join schemas s on s.oid = p.pronamespace
                )
                select name || ' of ' || owner::regrole from objects where owner <> 'app_owner'::regrole
                """
            )
        );
    }

    [Fact]
    public async Task ServicesEnterOnlyOurDatabase()
    {
        await using var admin = await database.OpenAsync("postgres");

        Assert.Equal(
            ["studio"],
            await admin.RowsAsync<string>(
                """
                select concat_ws(' ', datname, case when has_database_privilege('app', oid, 'temporary') then 'temporary' end)
                from pg_database where datallowconn and has_database_privilege('app', oid, 'connect') order by 1
                """
            )
        );
    }

    [Fact]
    public async Task ServicesDoNotEnterSchemasWithTables()
    {
        await using var admin = await database.OpenAsync("postgres");

        Assert.Equal(
            ["audit", "auth", "billing", "crm", "delivery", "jobs", "marketing"],
            await admin.RowsAsync<string>(
                $"select name::text from ({OurSchemas}) schemas where not has_schema_privilege('app', oid, 'usage') order by 1"
            )
        );
        Assert.Empty(
            await admin.RowsAsync<string>(
                "select nspname::text from pg_namespace where has_schema_privilege('app', oid, 'create')"
            )
        );
    }

    /// <summary>A right to a table would matter as soon as somebody opened its schema.</summary>
    [Fact]
    public async Task ServicesHaveNoRightToAnyTable()
    {
        await using var admin = await database.OpenAsync("postgres");

        Assert.Empty(
            await admin.RowsAsync<string>(
                """
                select c.oid::regclass::text from pg_class c
                where c.relkind in ('r', 'p', 'S') and c.relnamespace::regnamespace::text !~ '^(pg_|information_schema)'
                  and case when c.relkind = 'S' then has_sequence_privilege('app', c.oid, 'usage, select, update')
                           else has_table_privilege('app', c.oid, 'select, insert, update, delete, truncate, references, trigger')
                                or has_any_column_privilege('app', c.oid, 'select, insert, update, references') end
                """
            )
        );
    }

    /// <summary>
    /// What services may use without an endpoint. A new one has to be added here, so nobody opens anything by accident.
    /// </summary>
    [Fact]
    public async Task OnlyTheseHelpersAreOpen()
    {
        await using var admin = await database.OpenAsync("postgres");

        Assert.Equal(
            [
                "auth_internal.account_change",
                "auth_internal.account_create",
                "auth_internal.account_create_first",
                "auth_internal.account_list",
                "auth_internal.account_set_active",
                "auth_internal.account_set_temporary_password",
                "auth_internal.actor_id",
                "auth_internal.api_key_create",
                "auth_internal.api_key_list",
                "auth_internal.api_key_revoke",
                "auth_internal.api_key_use",
                "auth_internal.avatar_remove",
                "auth_internal.has_permission",
                "auth_internal.own_avatar",
                "auth_internal.own_avatar_set",
                "auth_internal.own_key_create",
                "auth_internal.own_password_change",
                "auth_internal.personal_key_use",
                "auth_internal.profile_find",
                "auth_internal.profile_key_revoke",
                "auth_internal.profile_keys",
                "auth_internal.profile_sessions",
                "auth_internal.profile_sessions_end",
                "auth_internal.profile_sign_ins",
                "auth_internal.session_end",
                "auth_internal.session_find",
                "auth_internal.session_open",
                "auth_internal.session_use",
                "auth_internal.sign_in_failed",
                "auth_internal.sign_in_find",
                "billing.invoice_balances",
                "billing.payment_days",
                "billing.today",
                "billing.waiting_charges",
                "billing_internal.charge_apply",
                "billing_internal.client_apply",
                "crm.today",
                "crm_feed.billing_client_changes_take",
                "crm_feed.billing_client_changes_waiting",
                "crm_feed.client_changes_take",
                "crm_feed.client_changes_waiting",
                "crm_internal.company_logo_set",
                "crm_internal.offer_document_drawn",
                "crm_internal.offer_document_read",
                "crm_internal.offer_file",
                "crm_internal.offer_mail_accepted",
                "crm_internal.offer_mail_read",
                "crm_internal.offer_mail_sent",
                "delivery_feed.charges_take",
                "delivery_feed.charges_waiting",
                "delivery_internal.client_apply",
                "jobs.task_error",
                "jobs_internal.task_fail",
                "jobs_internal.task_finish",
                "jobs_internal.task_published",
                "jobs_internal.task_start",
                "jobs_internal.tasks_take",
                "jobs_internal.tasks_waiting",
                "marketing.today",
                "marketing_internal.request_file",
                "marketing_internal.request_file_add",
                "marketing_internal.request_file_check",
            ],
            await admin.RowsAsync<string>(
                $"""
                select * from (
                    select p.pronamespace::regnamespace || '.' || p.proname as name
                    from pg_proc p join ({OurSchemas}) s on s.oid = p.pronamespace
                    where s.name !~ '_app$' and has_function_privilege('app', p.oid, 'execute')
                    union all
                    select c.oid::regclass::text from pg_class c join ({OurSchemas}) s on s.oid = c.relnamespace
                    where c.relkind = 'v' and s.name !~ '_app$' and has_table_privilege('app', c.oid, 'select')
                ) helpers
                order by name collate "C"
                """
            )
        );
    }

    /// <summary>Otherwise it could be used with the rights of the caller, or pick up an object of the same name.</summary>
    [Fact]
    public async Task RoutinesOfServicesRunAsTheOwnerWithAFixedPath()
    {
        await using var admin = await database.OpenAsync("postgres");

        Assert.Empty(
            await admin.RowsAsync<string>(
                $"""
                select p.oid::regprocedure::text from pg_proc p join ({OurSchemas}) schemas on schemas.oid = p.pronamespace
                where not coalesce(p.proconfig, '{"{}"}') @> array['search_path=pg_catalog, pg_temp']
                   -- It reads only a setting.
                   or (not p.prosecdef and p.proname <> 'actor_id' and has_function_privilege('app', p.oid, 'execute'))
                """
            )
        );
    }

    /// <summary>
    /// The rights of objects that do not exist yet. In a public schema a new object is open to the services, and everywhere
    /// else it is closed until its own file opens it.
    /// </summary>
    [Fact]
    public async Task ANewObjectIsOpenOnlyInAPublicSchema()
    {
        await using var migrator = await database.OpenAsync("app_migrator");
        // Never committed, so other tests do not see it.
        await using var transaction = await migrator.BeginTransactionAsync(TestContext.Current.CancellationToken);
        await migrator.ExecuteAsync("set local role app_owner");
        var schemas = await migrator.RowsAsync<string>($"select name::text from ({OurSchemas}) schemas");
        foreach (var schema in schemas)
        {
            await migrator.ExecuteAsync(
                $"""
                create view {schema}.new_view as select 1 as id;
                create function {schema}.new_function() returns integer language sql return 1;
                """
            );
        }

        string[] open =
        [
            "app: audit_app",
            "app: billing_app",
            "app: crm_app",
            "app: delivery_app",
            "app: jobs_app",
            "app: marketing_app",
            "app: presales_app",
        ];
        const string roles = "unnest(array['app', 'public']) role";
        Assert.Equal(
            open,
            await migrator.RowsAsync<string>(
                $"""
                select role || ': ' || relnamespace::regnamespace from pg_class, {roles}
                where relname = 'new_view' and has_table_privilege(role, oid, 'select') order by 1
                """
            )
        );
        Assert.Equal(
            open,
            await migrator.RowsAsync<string>(
                $"""
                select role || ': ' || pronamespace::regnamespace from pg_proc, {roles}
                where proname = 'new_function' and has_function_privilege(role, oid, 'execute') order by 1
                """
            )
        );
    }

    /// <summary>Asked from their connection, because this is what the services get.</summary>
    [Fact]
    public async Task AServiceHasItsLimitsAndCreatesNothing()
    {
        await using var connection = await database.OpenAsync("app");

        Assert.Equal(
            ["statement 10s, lock 2s, idle 10s"],
            await connection.RowsAsync<string>(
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
        await AssertDeniedAsync(connection, "select from crm.leads");
        await AssertDeniedAsync(connection, "delete from audit.change_log");
        await AssertDeniedAsync(connection, "set role app_owner");
    }

    private static async Task AssertDeniedAsync(NpgsqlConnection connection, string sql)
    {
        var error = await Assert.ThrowsAsync<PostgresException>(() => connection.ExecuteAsync(sql));
        Assert.True(error.SqlState == PostgresErrorCodes.InsufficientPrivilege, $"{sql}: {error.Message}");
    }
}
