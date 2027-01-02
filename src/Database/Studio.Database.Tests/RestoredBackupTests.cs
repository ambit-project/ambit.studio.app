using Npgsql;

namespace Studio.Database.Tests;

/// <summary>Portabase restores a backup without owners and rights, and the next migration puts them back.</summary>
public sealed class RestoredBackupTests(TestDatabase database)
{
    [Fact]
    public async Task TheMigrationGivesARestoredDatabaseTheSameOwnersAndRights()
    {
        var expected = await OwnersAndRightsAsync(TestDatabase.Name);
        Assert.NotEmpty(expected);

        // The second is a backup of what was restored.
        foreach (var (from, to) in new[] { (TestDatabase.Name, "restored"), ("restored", "restored_again") })
        {
            await database.RestoreCopyAsync(from, to);
            // Otherwise this test would prove nothing.
            Assert.NotEqual(expected, await OwnersAndRightsAsync(to));

            await database.MigrateAsync(to);

            Assert.Equal(expected, await OwnersAndRightsAsync(to));
            await using var service = await database.OpenAsync("postgres", to);
            await service.ExecuteAsync("set role app");
            await service.RowsAsync<Guid>("select id from crm_app.companies");
        }
    }

    /// <summary>A right is written for each role apart, and an object without any list has the one from PostgreSQL.</summary>
    private async Task<List<string>> OwnersAndRightsAsync(string name)
    {
        await using NpgsqlConnection admin = await database.OpenAsync("postgres", name);
        var lines = await admin.RowsAsync<string>(
            """
            with objects as (
                select 'schema ' || nspname as name, nspname as schema, nspowner as owner,
                       coalesce(nspacl, acldefault('n', nspowner)) as rights
                from pg_namespace
                union all
                select 'relation ' || oid::regclass, relnamespace::regnamespace::text, relowner,
                       coalesce(relacl, acldefault(case when relkind = 'S' then 's' else 'r' end::"char", relowner))
                from pg_class where relkind in ('r', 'p', 'v', 'm', 'S')
                union all
                select 'routine ' || oid::regprocedure, pronamespace::regnamespace::text, proowner,
                       coalesce(proacl, acldefault('f', proowner))
                from pg_proc
                union all
                select concat_ws(' ', 'default', defaclobjtype, nullif(defaclnamespace, 0)::regnamespace),
                       coalesce(nullif(defaclnamespace, 0)::regnamespace::text, 'every'), defaclrole, defaclacl
                from pg_default_acl
            )
            select concat_ws(' ', o.name, 'of', o.owner::regrole, '|', a.rights)
            from objects as o
            cross join lateral (
                select string_agg(concat_ws(' ', grantee::regrole, privilege_type), ', '
                                  order by grantee, privilege_type) as rights
                from aclexplode(o.rights)
            ) as a
            -- The script with the roles closes public, and it does not run for a copy.
            where o.schema !~ '^pg_' and o.schema <> 'information_schema' and o.name <> 'schema public'
            union all
            select 'schema public of ' || nspowner::regrole from pg_namespace where nspname = 'public'
            """
        );
        return [.. lines.Order(StringComparer.Ordinal)];
    }
}
