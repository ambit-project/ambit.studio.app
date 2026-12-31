using Studio.Seed.Database;
using Studio.Seed.Samples;

namespace Studio.Seed.Steps;

/// <summary>Requests for marketing. One request is one transaction, and one that is already there is left alone.</summary>
internal sealed class MarketingSeed(DateTime now) : ISeedStep
{
    public string Name => "Requests for marketing";

    public async Task<(int Added, int Existing)> RunAsync(SeedDatabase database)
    {
        var added = 0;
        foreach (var request in SampleRequests.All)
        {
            await database.WriteAsync(Guid.Empty, async work =>
            {
                // In the history, because a person could have changed the title.
                var exists = await work.OneAsync<bool>(
                    """
                    select exists (select from audit.change_log
                                   where table_schema = 'marketing' and table_name = 'requests' and after ->> 'title' = @Title)
                    """,
                    request
                );
                if (!exists)
                {
                    await AddAsync(work, request);
                    added++;
                }
            });
        }
        return (added, SampleRequests.All.Length - added);
    }

    private async Task AddAsync(SeedDatabase database, SampleRequest request)
    {
        await ActAsync(database, request.OrderedBy);
        // A day that has passed cannot be chosen, so the real one comes a moment later.
        var id = await database.CallAsync<Guid>(
            """
            call marketing_app.request_create(
                p_kind => @kind, p_title => @Title, p_due_on => marketing.today(), p_id => null, p_channel => @Channel,
                p_description => @Description)
            """,
            new
            {
                kind = request.Channel is null ? "campaign" : "social_post",
                request.Title,
                request.Channel,
                request.Description,
            }
        );
        await database.CorrectAsync(
            "marketing.requests",
            id,
            "due_on",
            DateOnly.FromDateTime(now.AddDays(request.DueIn))
        );
        foreach (var (step, _, text) in request.Steps)
        {
            await ActAsync(database, step is "take" or "submit" ? AccountsSeed.Marketing : request.OrderedBy);
            await database.ExecuteAsync(
                step switch
                {
                    "take" => "call marketing_app.request_take(@id, @version)",
                    "submit" => "call marketing_app.request_submit(@id, @text, @version)",
                    "return" => "call marketing_app.request_return(@id, @text, @version)",
                    "accept" => "call marketing_app.request_accept(@id, @version)",
                    "cancel" => "call marketing_app.request_cancel(@id, @version)",
                    _ => throw new InvalidOperationException($"There is no step {step}."),
                },
                new
                {
                    id,
                    text,
                    version = await database.OneAsync<long>(
                        "select row_version from marketing_app.requests where id = @id",
                        new { id }
                    ),
                }
            );
        }

        DateTime[] times = [At(request.DaysAgo, 0), .. request.Steps.Select((step, n) => At(step.DaysAgo, n + 1))];
        var isClosed = request.Steps is [.., { Name: "accept" or "cancel" }];
        await database.MoveToPastAsync("marketing.requests", id, times, isClosed ? "closed_at" : null);
        await database.MoveStagesToPastAsync("marketing.request_status_history", "request_id", id, times);

        if (request.Link is var (address, label))
        {
            await ActAsync(database, AccountsSeed.Marketing);
            var link = await database.CallAsync<Guid>(
                "call marketing_app.request_link_add(@id, @address, @label, null)",
                new
                {
                    id,
                    address,
                    label,
                }
            );
            await database.MoveToPastAsync("marketing.request_links", link, [times[^1]]);
        }
    }

    private DateTime At(int daysAgo, int half) => SampleLeads.AtWork(now.AddDays(-daysAgo), half);

    private static async Task ActAsync(SeedDatabase database, SamplePerson person) =>
        await database.ActAsync(
            await database.OneAsync<Guid>("select id from auth.users where login = @Login", person)
        );
}
