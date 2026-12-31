using Studio.Database.Tests.Skill;

namespace Studio.Database.Tests;

/// <summary>
/// What is in a public schema is an operation of the API, and its comment is the description. Read from the catalog, so a new
/// object is covered without a new test.
/// </summary>
public sealed class DescriptionsTests(TestDatabase database, ShopDatabase shop)
{
    // Marks such as @tool are for the program, so alone they say nothing.
    private const string Undescribed = """
        select name from (
            select c.oid::regclass::text as name, c.relnamespace as schema, obj_description(c.oid, 'pg_class') as text
            from pg_class c where c.relkind = 'v'
            union all
            select p.oid::regprocedure::text, p.pronamespace, obj_description(p.oid, 'pg_proc') from pg_proc p
        ) objects
        where schema::regnamespace::text ~ '_app$' and coalesce(regexp_replace(text, '@\w+', '', 'g'), '') !~ '\w'
        order by name
        """;

    [Fact]
    public async Task EveryOperationSaysWhatItDoes()
    {
        await using var admin = await database.OpenAsync("postgres");

        Assert.Empty(await admin.RowsAsync<string>(Undescribed));
    }

    [Fact]
    public async Task TheTemplatesSayItToo()
    {
        await using var admin = await shop.OpenAsync("postgres");

        Assert.Empty(await admin.RowsAsync<string>(Undescribed));
    }

    [Fact]
    public async Task AMissingDescriptionIsFound()
    {
        await using var migrator = await database.OpenAsync("app_migrator");
        // Never committed, so other tests do not see it.
        await using var transaction = await migrator.BeginTransactionAsync(TestContext.Current.CancellationToken);
        await migrator.ExecuteAsync(
            """
            set local role app_owner;
            create view crm_app.new_view as select 1 as id;
            create function crm_app.new_function() returns integer language sql return 1;
            comment on function crm_app.new_function is '@tool';
            comment on procedure crm_app.lead_win is null;
            """
        );

        Assert.Equal(
            ["crm_app.lead_win(uuid,bigint)", "crm_app.new_function()", "crm_app.new_view"],
            await migrator.RowsAsync<string>(Undescribed)
        );
    }
}
