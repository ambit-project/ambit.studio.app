namespace Studio.Seed.Database;

/// <summary>
/// Moves what has just been created into the past, in the same transaction. The procedures always use the clock, and that has
/// to stay so in the application. So only here, and only as the owner of the tables.
/// </summary>
internal static class Past
{
    extension(SeedDatabase database)
    {
        /// <summary>
        /// The first time is of creating, and the others are of the later changes, one for each. The column, when given, has the
        /// time of the last change.
        /// </summary>
        public async Task MoveToPastAsync(string table, Guid id, DateTime[] times, string? lastColumn = null)
        {
            var last = await database.OneAsync<long>(
                "select coalesce(max(id), 0) from audit.change_log where row_id = @id",
                new { id }
            );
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
        }

        /// <summary>
        /// Another value than the procedure has written a moment ago, in the row and in the newest entry that has this column.
        /// It leaves no entry of its own.
        /// </summary>
        public async Task CorrectAsync<T>(string table, Guid id, string column, T value)
        {
            var last = await database.OneAsync<long>(
                "select coalesce(max(id), 0) from audit.change_log where row_id = @id",
                new { id }
            );
            await database.ExecuteAsync($"update {table} set {column} = @value where id = @id", new { id, value });
            await database.ExecuteAsync(
                "delete from audit.change_log where row_id = @id and id > @last",
                new { id, last }
            );
            await database.ExecuteAsync(
                """
                update audit.change_log
                set after = after || jsonb_build_object(@column, @value)
                where id = (select max(h.id) from audit.change_log as h where h.row_id = @id and h.after ->> @column is not null)
                """,
                new
                {
                    id,
                    column,
                    value,
                }
            );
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
