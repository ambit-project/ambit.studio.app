using Studio.Seed.Database;
using Studio.Seed.Samples;

namespace Studio.Seed.Steps;

/// <summary>
/// Companies with people in them, leads and activities. One company is one transaction, and one that is already there is
/// left alone together with its leads.
/// </summary>
internal sealed class CompaniesSeed(DateTime now) : ISeedStep
{
    private static readonly (string Name, string Position)[] Contacts =
    [
        ("Jan Kowalczyk", "Owner"),
        ("Zofia Mazur", "Office manager"),
        ("Paweł Górski", "Head of IT"),
        ("Łucja Pawlak", "Accountant"),
    ];

    private static readonly string[] Reasons =
    [
        "Too expensive",
        "Chose another company",
        "No budget this year",
        "No answer for a month",
    ];

    private static readonly string[] Notes =
    [
        "They prefer calls before noon.\nThe office is closed on Fridays.",
        "Their present system is from 2014, and the support ends next year.",
        "The budget is decided in October. Send the offer earlier.",
    ];

    public string Name => "Companies with leads";

    public async Task<(int Added, int Existing)> RunAsync(SeedDatabase database)
    {
        var people = new Dictionary<string, Guid>();
        await database.WriteAsync(Guid.Empty, async work =>
        {
            foreach (var person in (SamplePerson[])[AccountsSeed.Manager, .. AccountsSeed.Sales])
            {
                people[person.Login] = await work.OneAsync<Guid>(
                    "select id from auth.users where login = @Login",
                    person
                );
            }
        });
        var leads = SampleLeads.Make(now).ToLookup(lead => lead.Company);
        var added = 0;
        for (var i = 0; i < SampleCompanies.All.Length; i++)
        {
            var company = SampleCompanies.All[i];
            // In the order of closing, so the first sale is also the first in time.
            SampleLead[] ofCompany = [.. leads[i].OrderBy(lead => lead.Last)];
            await database.WriteAsync(people[AccountsSeed.Manager.Login], async work =>
                added += await AddAsync(work, company, i, ofCompany, people) ? 1 : 0
            );
        }
        return (added, SampleCompanies.All.Length - added);
    }

    private async Task<bool> AddAsync(
        SeedDatabase database,
        SampleCompany company,
        int index,
        SampleLead[] leads,
        Dictionary<string, Guid> people
    )
    {
        if (
            await database.OneAsync<bool>(
                "select exists (select from crm_app.companies where tax_id = @TaxId and country_code = @Country)",
                company
            )
        )
        {
            return false;
        }
        var manager = people[AccountsSeed.Manager.Login];
        var since = leads.Select(lead => lead.Created).DefaultIfEmpty(now).Min().AddDays(-3);
        // Whoever sold there last. Some companies wait for somebody to take them.
        Guid? responsible = leads.Length == 0 || index % 6 == 5 ? null : people[leads[^1].Owner.Login];
        var id = await database.CallAsync<Guid>(
            """
            call crm_app.company_create(p_name => @Name, p_id => null, p_tax_id => @TaxId, p_phone => @phone,
                                        p_email => @email, p_address => @City, p_country_code => @Country,
                                        p_industry_code => @Industry, p_size_code => @Size,
                                        p_responsible_id => @responsible)
            """,
            new
            {
                company.Name,
                company.TaxId,
                company.City,
                company.Country,
                company.Industry,
                company.Size,
                phone = $"+48 22 555 01 {index:D2}",
                email = $"office@{company.Domain}",
                responsible,
            }
        );
        foreach (var (person, (name, position)) in Contacts.Index().Skip(index % 3).Take(1 + index % 2))
        {
            var contact = await database.CallAsync<Guid>(
                """
                call crm_app.contact_create(p_company_id => @id, p_name => @name, p_id => null, p_position => @position,
                                            p_phone => @phone, p_email => @email)
                """,
                new
                {
                    id,
                    name,
                    position,
                    phone = $"+48 60{person} 555 {index:D3}",
                    email = $"{name[0]}.{name.Split(' ')[1]}@{company.Domain}".ToLowerInvariant(),
                }
            );
            await database.MoveToPastAsync("crm.contacts", contact, [since]);
        }
        for (var i = 0; i < leads.Length; i++)
        {
            await database.ActAsync(people[leads[i].Owner.Login]);
            await AddLeadAsync(database, id, leads[i], Reasons[(index + i) % Reasons.Length]);
        }

        for (var i = 0; i < index % 3; i++)
        {
            var author = leads.Length > i ? people[leads[i].Owner.Login] : manager;
            await database.ActAsync(author);
            var note = await database.CallAsync<Guid>(
                "call crm_app.note_create(p_company_id => @id, p_body => @body, p_id => null)",
                new { id, body = Notes[(index + i) % Notes.Length] }
            );
            await database.MoveToPastAsync("crm.notes", note, [since.AddDays(1 + i)]);
        }

        await database.ActAsync(manager);
        var firstSale = leads.FirstOrDefault(lead => lead.IsWon);
        if (firstSale is null)
        {
            await database.MoveToPastAsync("crm.companies", id, [since]);
        }
        else
        {
            await database.MoveToPastAsync("crm.companies", id, [since, firstSale.Last], "client_since");
        }
        return true;
    }

    private static async Task AddLeadAsync(SeedDatabase database, Guid company, SampleLead lead, string reason)
    {
        var id = await database.CallAsync<Guid>(
            """
            call crm_app.lead_create(p_company_id => @company, p_title => @Title, p_estimated_value => @Value,
                                     p_id => null, p_currency_code => @Currency)
            """,
            new
            {
                company,
                lead.Title,
                lead.Value,
                lead.Currency,
            }
        );
        var version = await database.OneAsync<long>("select row_version from crm_app.leads where id = @id", new { id });
        foreach (var (stage, _) in lead.Moves)
        {
            var call = stage switch
            {
                "won" => "call crm_app.lead_win(p_id => @id, p_row_version => @version)",
                "lost" => "call crm_app.lead_lose(p_id => @id, p_reason => @reason, p_row_version => @version)",
                _ => "call crm_app.lead_change_stage(p_id => @id, p_stage => @stage, p_row_version => @version)",
            };
            version = await database.CallAsync<long>(
                call,
                new
                {
                    id,
                    version,
                    stage,
                    reason,
                }
            );
        }

        if (lead.Moves is [{ At: var first }, _, _])
        {
            // The stage changes at any time, but nobody meets at night.
            var start = SampleLeads.AtWork(first, first.Minute % 14);
            await AddActivityAsync(database, "meeting", $"First meeting: {lead.Title}", id, start, lead.Created);
        }
        if (lead.NextStep is { } next)
        {
            await AddActivityAsync(database, "follow_up", $"Call about: {lead.Title}", id, next, null);
        }

        DateTime[] times = [lead.Created, .. lead.Moves.Select(move => move.At)];
        var isClosed = lead.Moves is [.., { Stage: "won" or "lost" }];
        await database.MoveToPastAsync("crm.leads", id, times, isClosed ? "closed_at" : null);
        await database.MoveStagesToPastAsync("crm.lead_stage_history", "lead_id", id, times);
    }

    /// <summary>With the time of planning it is one that is already done.</summary>
    private static async Task AddActivityAsync(
        SeedDatabase database,
        string kind,
        string title,
        Guid lead,
        DateTime start,
        DateTime? planned
    )
    {
        var id = await database.CallAsync<Guid>(
            """
            call crm_app.activity_create(p_kind => @kind, p_title => @title, p_starts_at => @start, p_id => null,
                                         p_ends_at => @end, p_lead_id => @lead)
            """,
            new
            {
                kind,
                title,
                start,
                end = start.AddMinutes(30),
                lead,
            }
        );
        if (planned is { } created)
        {
            var version = await database.OneAsync<long>(
                "select row_version from crm_app.activities where id = @id",
                new { id }
            );
            await database.ExecuteAsync("call crm_app.activity_complete(@id, @version)", new { id, version });
            await database.MoveToPastAsync("crm.activities", id, [created, start.AddMinutes(30)], "done_at");
            // It happened then and not today.
            var action = await database.OneAsync<Guid>(
                "select id from crm_app.sales_actions where activity_id = @id",
                new { id }
            );
            await database.MoveToPastAsync("crm.sales_actions", action, [start.AddMinutes(30)]);
        }
    }
}
