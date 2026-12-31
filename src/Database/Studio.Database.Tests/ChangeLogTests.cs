using System.Text.Json;

namespace Studio.Database.Tests;

public sealed class ChangeLogTests(TestDatabase database)
{
    private const string Triggers = """
        select t.tgrelid as id, n.nspname || '.' || c.relname as name,
               string_to_array(encode(t.tgargs, 'escape'), '\000') as arguments
        from pg_trigger t
        join pg_class c on c.oid = t.tgrelid
        join pg_namespace n on n.oid = c.relnamespace
        where t.tgfoid = 'audit.log_change()'::regprocedure
        """;

    /// <summary>
    /// A new column gets a history by itself. The list in the file makes somebody decide: add the column there, or leave it
    /// out in the trigger of the table, which every secret needs.
    /// </summary>
    [Fact]
    public async Task OnlyTheseColumnsHaveAHistory()
    {
        var file = await File.ReadAllTextAsync(
            $"{RepositoryFiles.Root}/db/followed-columns.json",
            TestContext.Current.CancellationToken
        );
        var planned = JsonSerializer
            .Deserialize<Dictionary<string, string[]>>(file)!
            .Select(table => $"{table.Key}: {string.Join(", ", table.Value)}");
        await using var admin = await database.OpenAsync("postgres");

        var found = await admin.RowsAsync<string>(
            $"""
            select followed.name || ': ' || string_agg(a.attname, ', ' order by a.attname collate "C")
            from ({Triggers}) followed
            join pg_attribute a on a.attrelid = followed.id and a.attnum > 0 and not a.attisdropped
            where a.attname <> all (followed.arguments)
            group by followed.name order by followed.name collate "C"
            """
        );

        Assert.Equal(planned, found);
    }

    /// <summary>The database accepts a misspelled one, and then the column would have a history.</summary>
    [Fact]
    public async Task TheTriggersNameOnlyColumnsThatExist()
    {
        await using var admin = await database.OpenAsync("postgres");

        Assert.Empty(
            await admin.RowsAsync<string>(
                $"""
                select followed.name || '.' || argument
                from ({Triggers}) followed, unnest(followed.arguments) argument
                where argument <> '' and not exists (
                    select from pg_attribute
                    where attrelid = followed.id and attname = argument and attnum > 0 and not attisdropped)
                """
            )
        );
    }

    [Fact]
    public async Task AChangeShowsWhoAndOnlyWhatChanged()
    {
        var anna = await database.AddPersonAsync(["sales"]);
        await using var admin = await database.OpenAsync("postgres");
        await admin.ActAsAsync(anna.Id);

        await admin.ExecuteAsync(
            "update auth.users set name = 'Anna', password_hash = 'x' where id = @anna",
            new { anna = anna.Id }
        );
        // Only a column without history.
        await admin.ExecuteAsync("update auth.users set password_hash = 'y' where id = @anna", new { anna = anna.Id });
        await admin.ExecuteAsync("delete from auth.user_roles where user_id = @anna", new { anna = anna.Id });

        Assert.Equal(
            ["""users {"name": "Test Person"} -> {"name": "Anna"}""", """user_roles {"role": "sales"} -> {}"""],
            await admin.RowsAsync<string>(
                """
                select format('%s %s -> %s', table_name, before, after) from audit.change_log
                where row_id = @anna and actor_id = @anna and before <> '{}' order by id
                """,
                new { anna = anna.Id }
            )
        );
    }

    [Fact]
    public async Task NothingChangesWithoutAKnownPerson()
    {
        var anna = await database.AddPersonAsync(["sales"]);
        await using var admin = await database.OpenAsync("postgres");

        await admin.AssertRefusedAsync(
            "U0001",
            "update auth.users set name = 'X' where id = @anna",
            new { anna = anna.Id }
        );
    }
}
