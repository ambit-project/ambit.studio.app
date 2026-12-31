using Studio.Seed.Database;
using Studio.Seed.Samples;

namespace Studio.Seed.Steps;

/// <summary>What pre-sales has found. One prospect is one transaction, and one that is already there is left alone.</summary>
internal sealed class ProspectsSeed(DateTime now) : ISeedStep
{
    public string Name => "Prospects of pre-sales";

    public async Task<(int Added, int Existing)> RunAsync(SeedDatabase database)
    {
        var added = 0;
        foreach (var prospect in SampleProspects.All)
        {
            await database.WriteAsync(Guid.Empty, async work =>
            {
                if (await FindAsync(work, "prospects", prospect.Name) is null)
                {
                    await AddAsync(work, prospect);
                    added++;
                }
            });
        }
        return (added, SampleProspects.All.Length - added);
    }

    private async Task AddAsync(SeedDatabase database, SampleProspect prospect)
    {
        await ActAsync(database, AccountsSeed.Presales);
        var id = await database.CallAsync<Guid>(
            """
            call presales_app.prospect_create(
                p_name => @Name, p_temperature => @Temperature, p_id => null, p_website => @Website, p_note => @Note)
            """,
            prospect
        );
        foreach (var (step, person, _, text) in prospect.Steps)
        {
            await ActAsync(database, person);
            await database.ExecuteAsync(
                step switch
                {
                    "take" => "call presales_app.prospect_take(@id, @version)",
                    "release" => "call presales_app.prospect_release(@id, @version)",
                    "reject" => "call presales_app.prospect_reject(@id, @text, @version)",
                    "attach" => "call presales_app.prospect_attach(@id, @company, @version)",
                    _ => throw new InvalidOperationException($"There is no step {step}."),
                },
                new
                {
                    id,
                    text,
                    company = step is "attach" ? await FindAsync(database, "companies", text!) : null,
                    version = await database.OneAsync<long>(
                        "select row_version from presales_app.prospects where id = @id",
                        new { id }
                    ),
                }
            );
        }
        await database.MoveToPastAsync(
            "crm.prospects",
            id,
            [At(prospect.DaysAgo, 0), .. prospect.Steps.Select((step, n) => At(step.DaysAgo, n + 1))]
        );
    }

    /// <summary>In the history, because a person could have changed the name.</summary>
    private static Task<Guid?> FindAsync(SeedDatabase database, string table, string name) =>
        database.OneAsync<Guid?>(
            """
            select (select row_id from audit.change_log
                    where table_schema = 'crm' and table_name = @table and after ->> 'name' = @name order by id limit 1)
            """,
            new { table, name }
        );

    private DateTime At(int daysAgo, int half) => SampleLeads.AtWork(now.AddDays(-daysAgo), half);

    private static async Task ActAsync(SeedDatabase database, SamplePerson person) =>
        await database.ActAsync(
            await database.OneAsync<Guid>("select id from auth.users where login = @Login", person)
        );
}
