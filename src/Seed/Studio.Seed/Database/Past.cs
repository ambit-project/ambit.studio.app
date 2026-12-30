namespace Studio.Seed.Database;

/// <summary>
/// Moves what has just been created into the past, in the same transaction. The procedures always use the clock, and that has
/// to stay so in the application. So only here, and only as the owners of the tables.
/// </summary>
internal static class Past
{
    extension(SeedDatabase database)
    {
        /// <summary>
        /// The first time is of creating, and the others are of the later changes, one for each. The column, when given, has the
        /// time of the last change. The owner is the one of the table.
        /// </summary>
        public async Task MoveToPastAsync(
            string owner,
            string table,
            Guid id,
            DateTime[] times,
            string? lastColumn = null
        )
        {
            await database.BecomeAsync(SeedDatabase.Audit);
            var last = await database.OneAsync<long>(
                "select coalesce(max(id), 0) from audit.change_log where row_id = @id",
                new { id }
            );
            await database.BecomeAsync(owner);
            var change = lastColumn is null ? "" : $", {lastColumn} = @last";
            await database.ExecuteAsync(
                $"update {table} set created_at = @first{change} where id = @id",
                new
                {
                    id,
                    first = times[0],
                    last = times[^1],
                }
            );

            await database.BecomeAsync(SeedDatabase.Audit);
            // The move itself is not a change that anybody made.
            await database.ExecuteAsync(
                "delete from audit.change_log where row_id = @id and id > @last",
                new { id, last }
            );
            await database.ExecuteAsync(
                """
                update audit.change_log h
                set changed_at = t.at,
                    -- The same time is also inside of the entry.
                    after = case when h.after ->> @column is null then h.after
                                 else h.after || jsonb_build_object(@column, t.at) end
                from (select id, row_number() over (order by id) as n from audit.change_log where row_id = @id) numbered
                join unnest(@times) with ordinality as t (at, n) on t.n = numbered.n
                where h.id = numbered.id
                """,
                new
                {
                    id,
                    times,
                    column = lastColumn ?? "",
                }
            );
            await database.BecomeAsync(owner);
        }

        /// <summary>The same for a table of stages, where the column has the id of what went through them.</summary>
        public Task MoveStagesToPastAsync(string table, string column, Guid id, DateTime[] times) =>
            database.ExecuteAsync(
                $"""
                update {table} h
                set changed_at = t.at
                from (select id, row_number() over (order by id) as n from {table} where {column} = @id) numbered
                join unnest(@times) with ordinality as t (at, n) on t.n = numbered.n
                where h.id = numbered.id
                """,
                new { id, times }
            );
    }
}
