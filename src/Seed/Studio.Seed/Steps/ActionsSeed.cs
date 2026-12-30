using Studio.Seed.Database;
using Studio.Seed.Samples;

namespace Studio.Seed.Steps;

/// <summary>
/// What the sales people have done, and what waits for them today and in the next days. Works also with companies and leads
/// that were there before this step.
/// </summary>
internal sealed class ActionsSeed(DateTime now) : ISeedStep
{
    /// <summary>In how many hours from now. The later ones move to working hours.</summary>
    private static readonly (string Kind, string Title, int Hours)[] Plans =
    [
        ("call", "Call back about the price", 1),
        ("task", "Prepare the offer", 2),
        ("meeting", "Show the prototype", 24),
        ("call", "Ask about the decision", 48),
        ("task", "Send the contract", 72),
        ("meeting", "Go through the scope", 96),
    ];

    public string Name => "Actions of sales people";

    public async Task<(int Added, int Existing)> RunAsync(SeedDatabase database)
    {
        var added = 0;
        var existing = 0;
        foreach (var person in AccountsSeed.Sales)
        {
            await database.WriteAsync(Guid.Empty, async work =>
            {
                var id = await work.OneAsync<Guid>("select id from auth.users where login = @Login", person);
                await work.ActAsync(id);
                // Without those that came from done activities, because the companies bring them.
                var count = await work.OneAsync<int>(
                    "select count(*) from crm_app.sales_actions where user_id = @id and activity_id is null",
                    new { id }
                );
                existing += count;
                if (count == 0)
                {
                    added += await AddAsync(work, person, id);
                }
            });
        }
        return (added, existing);
    }

    private async Task<int> AddAsync(SeedDatabase database, SamplePerson person, Guid id)
    {
        var leads = await database.AllAsync<WorkedLead>(
            """
            select id, company_id as CompanyId, created_at as CreatedAt, closed_at as ClosedAt from crm_app.leads
            where owner_id = @id and created_at < @now order by created_at, id
            """,
            new { id, now }
        );
        var actions = SampleActions.Make(person, leads, now);
        foreach (var action in actions)
        {
            var added = await database.CallAsync<Guid>(
                """
                call crm_app.action_log(p_kind => @Kind, p_id => null, p_company_id => @Company, p_lead_id => @Lead,
                                        p_comment => @Comment)
                """,
                action
            );
            await database.MoveToPastAsync("crm.sales_actions", added, [action.At], "happened_at");
        }
        await database.ExecuteAsync(
            """
            update crm.recent_companies r set chosen_at = a.last
            from (select company_id, max(happened_at) as last from crm.sales_actions where user_id = @id group by company_id) a
            where r.user_id = @id and r.company_id = a.company_id
            """,
            new { id }
        );

        var companies = actions.Select(action => action.Company).Distinct().Reverse().ToList();
        foreach (var (i, (kind, title, hours)) in Plans.Index())
        {
            if (companies.Count == 0)
            {
                break;
            }
            var time = now.AddHours(hours);
            var start = hours < 24 ? time.Date.AddHours(time.Hour) : SampleLeads.AtWork(time, 2 * i);
            await database.ExecuteAsync(
                """
                call crm_app.activity_create(p_kind => @kind, p_title => @title, p_starts_at => @start, p_id => null,
                                             p_company_id => @company)
                """,
                new
                {
                    kind,
                    title,
                    start,
                    company = companies[i % companies.Count],
                }
            );
        }
        return actions.Count;
    }
}
