namespace Studio.Seed.Samples;

/// <summary>An open lead as it is in the database, because an offer belongs into its story.</summary>
internal sealed record OfferedLead(
    Guid Id,
    Guid OwnerId,
    string Title,
    string Stage,
    decimal Value,
    DateTime StageSince,
    DateTime? LastAction,
    bool IsOfClient
);

internal sealed record SampleLine(string Description, decimal Price);

/// <summary>The moves are in the order of time: approved, sent, and won or lost.</summary>
internal sealed record SampleOffer(
    OfferedLead Lead,
    SampleLine[] Lines,
    DateTime Created,
    DateTime ValidUntil,
    StageMove[] Moves
);

/// <summary>
/// Offers in each state. Most of the leads in the stage "offer" have one that waits for an answer. The same choices each
/// time, only the dates move with the day of the run.
/// </summary>
internal static class SampleOffers
{
    /// <summary>What the work consists of, and how many percent of the price each part is.</summary>
    private static readonly Dictionary<string, (string Description, int Percent)[]> Parts = new()
    {
        ["New website"] = [("Design of the pages", 30), ("Pages and a system to change them", 55), ("Training", 15)],
        ["Online shop"] =
        [
            ("Shop with a catalogue of products", 60),
            ("Payments and deliveries", 25),
            ("Moving the products from the old shop", 15),
        ],
        ["Warehouse application"] =
        [
            ("Analysis and a prototype", 15),
            ("Application for the warehouse", 65),
            ("Scanners and labels", 20),
        ],
        ["Moving to the cloud"] = [("Plan and preparation", 25), ("Moving the servers and the data", 75)],
        ["Hosting and domains"] = [("Hosting for a year", 80), ("Domains and certificates for a year", 20)],
        ["IT support for a year"] = [("Support on working days", 85), ("Review of the computers twice a year", 15)],
        ["Backup and monitoring"] = [("Backup every night, with a test each month", 60), ("Monitoring", 40)],
    };

    /// <summary>In the order of creating, so the numbers go with the dates.</summary>
    public static SampleOffer[] Make(IReadOnlyList<OfferedLead> leads, DateTime now) =>
        [
            .. leads
                .Where(lead => lead.Stage == "offer")
                .SelectMany((lead, index) => OfOffered(lead, index, now))
                .Concat(
                    leads.Where(lead => lead.Stage == "contacted").SelectMany((lead, i) => OfContacted(lead, i, now))
                )
                .OrderBy(offer => offer.Created),
        ];

    /// <summary>The first offer was sent when the lead came to this stage.</summary>
    private static SampleOffer[] OfOffered(OfferedLead lead, int index, DateTime now)
    {
        var sent = lead.StageSince;
        switch (index % 6)
        {
            // Out of date after a week, when the lead is old enough.
            case 1:
                return [Sent(lead, sent, days: 7)];
            // Too expensive, so there is a cheaper one.
            case 3:
                var lost = sent + (now - sent) / 3;
                return
                [
                    Sent(lead, sent, days: 30, last: new("lost", lost)),
                    Sent(lead, lost + (now - lost) / 2, days: 30, percent: 90),
                ];
            // Only for a client, because the first sale of a company has a longer story.
            case 4 when lead.IsOfClient:
                // Nothing happens with a lead after it is closed.
                var last = lead.LastAction > sent ? lead.LastAction.Value : sent;
                return [Sent(lead, sent, days: 30, last: new("won", last + (now - last) / 2))];
            default:
                return [Sent(lead, sent, days: 30)];
        }
    }

    private static SampleOffer[] OfContacted(OfferedLead lead, int index, DateTime now)
    {
        var created = lead.StageSince + (now - lead.StageSince) / 2;
        return (index % 3) switch
        {
            0 => [new(lead, Lines(lead, 100), created, created.AddDays(30), [])],
            1 => [new(lead, Lines(lead, 100), created, created.AddDays(30), [new("approved", created.AddMinutes(30))])],
            _ => [],
        };
    }

    private static SampleOffer Sent(
        OfferedLead lead,
        DateTime sent,
        int days,
        StageMove? last = null,
        int percent = 100
    ) =>
        new(
            lead,
            Lines(lead, percent),
            sent.AddMinutes(-90),
            sent.AddDays(days),
            [new("approved", sent.AddMinutes(-20)), new("sent", sent), .. last is null ? [] : new[] { last }]
        );

    /// <summary>Together exactly the value of the lead, or the given part of it.</summary>
    private static SampleLine[] Lines(OfferedLead lead, int percent)
    {
        var whole = decimal.Round(lead.Value * percent / 100, 2);
        // A person could have changed the title.
        var parts = Parts.GetValueOrDefault(lead.Title) ?? [(lead.Title, 100)];
        var lines = parts
            .Select(part => new SampleLine(part.Description, decimal.Round(whole * part.Percent / 100, 2)))
            .ToArray();
        lines[^1] = lines[^1] with { Price = whole - lines[..^1].Sum(line => line.Price) };
        return lines;
    }
}
