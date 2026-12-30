using Studio.Seed.Database;

namespace Studio.Seed.Steps;

/// <summary>So that every calendar has something without a company: two weeks back and four ahead.</summary>
internal sealed class MeetingsSeed(DateTime now) : ISeedStep
{
    private const string Title = "Sales meeting";

    public string Name => "Meetings of the team";

    public async Task<(int Added, int Existing)> RunAsync(SeedDatabase database)
    {
        SamplePerson[] people = [AccountsSeed.Manager, .. AccountsSeed.Sales];
        var added = 0;
        foreach (var person in people)
        {
            await database.WriteAsync(SeedDatabase.Auth, Guid.Empty, async work =>
            {
                var id = await work.OneAsync<Guid>("select id from auth.users where login = @Login", person);
                await work.ActAsync(SeedDatabase.Crm, id);
                added += await AddAsync(work, id) ? 1 : 0;
            });
        }
        return (added, people.Length - added);
    }

    private async Task<bool> AddAsync(SeedDatabase database, Guid person)
    {
        if (
            await database.OneAsync<bool>(
                "select exists (select from crm_app.activities where assignee_id = @person and title = @Title)",
                new { person, Title }
            )
        )
        {
            return false;
        }
        var monday = now.Date.AddDays(-(((int)now.DayOfWeek + 6) % 7));
        for (var week = -2; week <= 4; week++)
        {
            var start = monday.AddDays(7 * week).AddHours(8);
            await database.ExecuteAsync(
                """
                call crm_app.activity_create(p_kind => 'meeting', p_title => @Title, p_starts_at => @start, p_id => null,
                                             p_ends_at => @end)
                """,
                new
                {
                    Title,
                    start,
                    end = start.AddHours(1),
                }
            );
        }
        return true;
    }
}
