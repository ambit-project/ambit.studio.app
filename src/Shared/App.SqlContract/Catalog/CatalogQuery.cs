using Npgsql;

namespace App.SqlContract.Catalog;

/// <summary>Reads everything about the schemas in one trip to the database.</summary>
internal static class CatalogQuery
{
    private const string Schemas = "select nspname::text from pg_namespace where nspname = any ($1)";

    private const string Objects = """
        select c.oid::bigint, n.nspname::text, c.relname::text, 'v'::"char", o.rolname::text, o.rolsuper or o.rolbypassrls,
               has_table_privilege(c.oid, 'select'), false, true,
               (select r.ev_action::text from pg_rewrite r where r.ev_class = c.oid and r.rulename = '_RETURN'),
               obj_description(c.oid, 'pg_class')
        from pg_class c
        join pg_namespace n on n.oid = c.relnamespace
        join pg_roles o on o.oid = c.relowner
        where n.nspname = any ($1) and c.relkind in ('v', 'm')
        union all
        select p.oid::bigint, n.nspname::text, p.proname::text, p.prokind, o.rolname::text, o.rolsuper or o.rolbypassrls,
               has_function_privilege(p.oid, 'execute'), p.provolatile = 'v', p.proretset, null,
               obj_description(p.oid, 'pg_proc')
        from pg_proc p
        join pg_namespace n on n.oid = p.pronamespace
        join pg_roles o on o.oid = p.proowner
        where n.nspname = any ($1) and p.prokind in ('f', 'p')
        """;

    private const string Columns = """
        select a.attrelid::bigint, a.attname::text, a.atttypid::bigint, a.atttypmod, col_description(a.attrelid, a.attnum)
        from pg_attribute a
        join pg_class c on c.oid = a.attrelid
        join pg_namespace n on n.oid = c.relnamespace
        where n.nspname = any ($1) and c.relkind in ('v', 'm', 'c') and a.attnum > 0 and not a.attisdropped
        order by a.attrelid, a.attnum
        """;

    private const string Signatures = """
        select p.oid::bigint, coalesce(p.proallargtypes, p.proargtypes::oid[])::bigint[], p.proargmodes, p.proargnames,
               p.pronargdefaults::int
        from pg_proc p
        join pg_namespace n on n.oid = p.pronamespace
        where n.nspname = any ($1) and p.prokind in ('f', 'p')
        """;

    // With the elements of arrays and the base types of domains.
    private const string Types = """
        with recursive used (oid) as (
            select a.atttypid
            from pg_attribute a
            join pg_class c on c.oid = a.attrelid
            join pg_namespace n on n.oid = c.relnamespace
            where n.nspname = any ($1) and c.relkind in ('v', 'm', 'c') and a.attnum > 0 and not a.attisdropped
            union
            select unnest(coalesce(p.proallargtypes, p.proargtypes::oid[]))
            from pg_proc p
            join pg_namespace n on n.oid = p.pronamespace
            where n.nspname = any ($1) and p.prokind in ('f', 'p')
            union
            select x.oid
            from used u
            join pg_type t on t.oid = u.oid
            cross join lateral (values (case when t.typcategory = 'A' then t.typelem end), (nullif(t.typbasetype, 0))) x (oid)
            where x.oid is not null
        )
        select t.oid::bigint, n.nspname::text, t.typname::text, t.typtype, t.typcategory = 'A', t.typelem::bigint,
               t.typbasetype::bigint, t.typtypmod, t.typrelid::bigint
        from pg_type t
        join pg_namespace n on n.oid = t.typnamespace
        where t.oid in (select u.oid from used u)
        """;

    // Of the tables that the views read.
    private const string NotNullColumns = """
        select distinct a.attrelid::bigint, a.attnum::int
        from pg_depend d
        join pg_rewrite r on r.oid = d.objid
        join pg_class v on v.oid = r.ev_class
        join pg_namespace n on n.oid = v.relnamespace
        join pg_attribute a on a.attrelid = d.refobjid and a.attnum = d.refobjsubid
        where n.nspname = any ($1) and v.relkind in ('v', 'm') and d.classid = 'pg_rewrite'::regclass
          and d.refclassid = 'pg_class'::regclass and a.attnotnull
        """;

    public static async Task<RawCatalog> ReadAsync(
        NpgsqlDataSource db,
        IEnumerable<string> schemas,
        CancellationToken cancellationToken
    )
    {
        await using var batch = db.CreateBatch();
        var names = schemas.ToArray();
        foreach (var query in (string[])[Schemas, Objects, Columns, Signatures, Types, NotNullColumns])
        {
            batch.BatchCommands.Add(new NpgsqlBatchCommand(query) { Parameters = { new() { Value = names } } });
        }
        await using var reader = await batch.ExecuteReaderAsync(cancellationToken);

        var found = await ReadAllAsync(reader, row => row.GetString(0), cancellationToken);
        var objects = await ReadAllAsync(
            reader,
            row => new RawObject(
                row.GetInt64(0),
                row.GetString(1),
                row.GetString(2),
                row.GetChar(3),
                row.GetString(4),
                row.GetBoolean(5),
                row.GetBoolean(6),
                row.GetBoolean(7),
                row.GetBoolean(8),
                Optional<string>(row, 9),
                Optional<string>(row, 10)
            ),
            cancellationToken
        );
        var columns = await ReadAllAsync(
            reader,
            row =>
                (
                    Relation: row.GetInt64(0),
                    Column: new RawColumn(row.GetString(1), row.GetInt64(2), row.GetInt32(3), Optional<string>(row, 4))
                ),
            cancellationToken
        );
        var signatures = await ReadAllAsync(
            reader,
            row =>
                (
                    Id: row.GetInt64(0),
                    Signature: new RawSignature(
                        row.GetFieldValue<long[]>(1),
                        Optional<char[]>(row, 2),
                        Optional<string[]>(row, 3),
                        row.GetInt32(4)
                    )
                ),
            cancellationToken
        );
        var types = await ReadAllAsync(
            reader,
            row => new RawType(
                row.GetInt64(0),
                row.GetString(1),
                row.GetString(2),
                row.GetChar(3),
                row.GetBoolean(4),
                row.GetInt64(5),
                row.GetInt64(6),
                row.GetInt32(7),
                row.GetInt64(8)
            ),
            cancellationToken
        );
        var notNull = await ReadAllAsync(reader, row => (row.GetInt64(0), row.GetInt32(1)), cancellationToken);

        return new RawCatalog(
            found.ToHashSet(),
            objects,
            columns.ToLookup(column => column.Relation, column => column.Column),
            signatures.ToDictionary(signature => signature.Id, signature => signature.Signature),
            types.ToDictionary(type => type.Id),
            notNull.ToHashSet()
        );
    }

    /// <summary>All rows of one query, and moves to the next one.</summary>
    private static async Task<List<T>> ReadAllAsync<T>(
        NpgsqlDataReader reader,
        Func<NpgsqlDataReader, T> read,
        CancellationToken cancellationToken
    )
    {
        List<T> rows = [];
        while (await reader.ReadAsync(cancellationToken))
        {
            rows.Add(read(reader));
        }
        await reader.NextResultAsync(cancellationToken);
        return rows;
    }

    private static T? Optional<T>(NpgsqlDataReader row, int column)
        where T : class => row.IsDBNull(column) ? null : row.GetFieldValue<T>(column);
}
