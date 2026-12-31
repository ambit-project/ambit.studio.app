using Studio.Seed.Database;
using Studio.Seed.Samples;

namespace Studio.Seed.Steps;

/// <summary>
/// Offers of the open leads, also of those that were there before this step. All of it is one transaction, because the
/// numbers go with the dates. No mail goes out: the clients have got the offers in another way. The worker draws the PDF of
/// each, now or when it is started.
/// </summary>
internal sealed class OffersSeed(DateTime now) : ISeedStep
{
    public string Name => "Offers";

    public async Task<(int Added, int Existing)> RunAsync(SeedDatabase database)
    {
        var (added, existing) = (0, 0);
        await database.WriteAsync(Guid.Empty, async work =>
        {
            // Who sees the leads of everybody.
            await work.ActAsync(
                await work.OneAsync<Guid>("select id from auth.users where login = @Login", AccountsSeed.Manager)
            );
            var companies = SampleCompanies.All.Select(company => company.TaxId).ToArray();
            existing = await work.OneAsync<int>(
                """
                select count(*)::integer from crm_app.offers as o
                join crm_app.companies as c on c.id = o.company_id where c.tax_id = any(@companies)
                """,
                new { companies }
            );
            if (existing == 0)
            {
                foreach (var offer in SampleOffers.Make(await FindLeadsAsync(work, companies), now))
                {
                    await AddAsync(work, offer);
                    added++;
                }
            }
        });
        return (added, existing);
    }

    /// <summary>Of the sample people in the sample companies, and nothing that a person has added elsewhere.</summary>
    private Task<List<OfferedLead>> FindLeadsAsync(SeedDatabase database, string[] companies) =>
        database.AllAsync<OfferedLead>(
            """
            select l.id, l.owner_id as OwnerId, l.title, l.stage, l.estimated_value as Value, h.since as StageSince,
                   (select max(a.happened_at) from crm.sales_actions as a where a.lead_id = l.id) as LastAction,
                   coalesce(c.client_since < h.since, false) as IsOfClient
            from crm.leads as l
            join crm.companies as c on c.id = l.company_id
            join auth.users as u on u.id = l.owner_id
            cross join lateral (
                select max(s.changed_at) as since from crm.lead_stage_history as s where s.lead_id = l.id) as h
            where l.stage in ('contacted', 'offer') and l.estimated_value > 0 and h.since < @now
              and c.tax_id = any(@companies) and u.login = any(@people)
            order by l.created_at, l.id
            """,
            new
            {
                now,
                companies,
                people = AccountsSeed.Sales.Select(person => person.Login).ToArray(),
            }
        );

    private static async Task AddAsync(SeedDatabase database, SampleOffer offer)
    {
        await database.ActAsync(offer.Lead.OwnerId);
        // The procedure takes no day from the past, so the right one comes later.
        var id = await database.CallAsync<Guid>(
            "call crm_app.offer_create(p_lead_id => @lead, p_valid_until => crm.today() + 30, p_id => null)",
            new { lead = offer.Lead.Id }
        );
        foreach (var line in offer.Lines)
        {
            await database.ExecuteAsync(
                """
                call crm_app.offer_line_add(
                    p_offer_id => @id, p_description => @Description, p_quantity => 1, p_unit_price => @Price,
                    p_row_version => @version, p_id => null)
                """,
                new
                {
                    id,
                    line.Description,
                    line.Price,
                    version = await VersionAsync(database, id),
                }
            );
        }
        foreach (var (status, _) in offer.Moves)
        {
            var call = status switch
            {
                "approved" => "call crm_app.offer_approve(p_id => @id, p_row_version => @version)",
                "sent" => "call crm_app.offer_mark_sent(p_id => @id, p_row_version => @version)",
                "won" => "call crm_app.offer_win(p_id => @id, p_row_version => @version)",
                _ => "call crm_app.offer_lose(p_id => @id, p_reason => 'Too expensive', p_row_version => @version)",
            };
            await database.ExecuteAsync(call, new { id, version = await VersionAsync(database, id) });
        }
        await MoveToPastAsync(database, id, offer);
    }

    private static Task<long> VersionAsync(SeedDatabase database, Guid offer) =>
        database.OneAsync<long>("select row_version from crm_app.offers where id = @offer", new { offer });

    private static async Task MoveToPastAsync(SeedDatabase database, Guid id, SampleOffer offer)
    {
        DateTime[] times =
        [
            offer.Created,
            // Each line changes the sum.
            .. offer.Lines.Select((_, index) => offer.Created.AddMinutes(5 * (index + 1))),
            .. offer.Moves.Select(move => move.At),
        ];
        await database.CorrectAsync("crm.offers", id, "valid_until", DateOnly.FromDateTime(offer.ValidUntil));
        await database.MoveToPastAsync("crm.offers", id, times);
        await database.ExecuteAsync(
            "update crm.offers set sent_at = @sent where id = @id and sent_at is not null",
            new { id, sent = offer.Moves.FirstOrDefault(move => move.Stage == "sent")?.At }
        );
        // What is printed has the same dates.
        await database.ExecuteAsync(
            """
            update crm.offer_documents
            set created_at = @approved,
                content = content || jsonb_build_object(
                    'approved_on', (@approved at time zone 'Europe/Warsaw')::date, 'valid_until', @until)
            where offer_id = @id
            """,
            new
            {
                id,
                approved = offer.Moves.FirstOrDefault()?.At,
                until = DateOnly.FromDateTime(offer.ValidUntil),
            }
        );
        if (offer.Moves is [.., { Stage: "won", At: var closed }])
        {
            await CloseLeadInPastAsync(database, offer.Lead.Id, closed);
        }
    }

    /// <summary>Only the last change of the lead, because the earlier ones have their times.</summary>
    private static async Task CloseLeadInPastAsync(SeedDatabase database, Guid lead, DateTime closed)
    {
        await database.CorrectAsync("crm.leads", lead, "closed_at", closed);
        // Everything written in this transaction has the time of its beginning.
        await database.ExecuteAsync(
            "update audit.change_log set changed_at = @closed where row_id = @lead and changed_at = now()",
            new { lead, closed }
        );
        await database.ExecuteAsync(
            "update crm.lead_stage_history set changed_at = @closed where lead_id = @lead and changed_at = now()",
            new { lead, closed }
        );
    }
}
