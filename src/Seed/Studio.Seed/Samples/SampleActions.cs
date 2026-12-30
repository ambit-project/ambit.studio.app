using Studio.Seed.Steps;

namespace Studio.Seed.Samples;

/// <summary>A lead as it is in the database, because actions belong between its beginning and its end.</summary>
internal sealed record WorkedLead(Guid Id, Guid CompanyId, DateTime CreatedAt, DateTime? ClosedAt);

internal sealed record SampleAction(string Kind, Guid Company, Guid? Lead, string? Comment, DateTime At);

/// <summary>
/// Thirteen weeks of work. Each person works in their own way, so the report has something to compare: one calls a lot, one
/// writes, and one does little but meets people. The same choices each time, only the dates move with the day of the run.
/// </summary>
internal static class SampleActions
{
    private const int Weeks = 13;
    private const int WeekOff = 5;

    /// <summary>How many a day, and how many of a hundred are calls and e-mails. The rest are meetings.</summary>
    private sealed record Style(string Login, int From, int To, int Calls, int Emails, bool HasWeekOff = false);

    private static readonly Style[] Styles =
    [
        new("anna.nowak", 4, 7, 72, 24),
        new("piotr.zak", 3, 6, 27, 67),
        new("kasia.wrona", 1, 3, 35, 20, HasWeekOff: true),
    ];

    private static readonly Dictionary<string, string[]> Comments = new()
    {
        ["call"] =
        [
            "Asked to call back next week.",
            "Interested, wants to see the price first.",
            "Did not answer, left a message.",
            "Talked about the schedule. They want to start next month.",
            "The decision is up to the owner.",
        ],
        ["email"] =
        [
            "Sent the offer.",
            "Sent references from a similar project.",
            "Answered questions about hosting.",
            "Reminded them about the offer.",
        ],
        ["meeting"] =
        [
            "Showed the prototype. They liked it.",
            "Went through the scope together.",
            "Met the owner and the head of IT.",
            "They compare us with one more company.",
        ],
    };

    public static List<SampleAction> Make(SamplePerson person, IReadOnlyList<WorkedLead> leads, DateTime now)
    {
        var index = Array.FindIndex(Styles, style => style.Login == person.Login);
        var style = Styles[index];
        // Not for secrets: the sample has to be the same each time.
        var random = new Random(2028 + index);
        var actions = new List<SampleAction>();
        for (var ago = 7 * Weeks - 1; ago >= 0; ago--)
        {
            var day = now.Date.AddDays(-ago);
            if (
                day.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday
                || (style.HasWeekOff && MondayOf(day) == MondayOf(now).AddDays(-7 * WeekOff))
            )
            {
                continue;
            }
            var count = random.Next(style.From, style.To + 1);
            for (var i = 0; i < count; i++)
            {
                // From 7:00 to 15:00 in UTC, which in Poland is from 8:00 or 9:00.
                var at = day.AddMinutes(7 * 60 + random.Next(8 * 60));
                if (Make(random, style, leads, at) is { } action && at < now)
                {
                    actions.Add(action);
                }
            }
        }
        return [.. actions.OrderBy(action => action.At)];
    }

    private static SampleAction? Make(Random random, Style style, IReadOnlyList<WorkedLead> leads, DateTime at)
    {
        var percent = random.Next(100);
        var kind =
            percent < style.Calls ? "call"
            : percent < style.Calls + style.Emails ? "email"
            : "meeting";
        var texts = Comments[kind];
        var comment = random.Next(100) < 40 ? texts[random.Next(texts.Length)] : null;
        // Some are about the company as a whole.
        var isAboutLead = random.Next(100) < 85;
        var open = leads.Where(lead => lead.CreatedAt <= at && (lead.ClosedAt is null || lead.ClosedAt >= at)).ToList();
        if (open.Count == 0)
        {
            return null;
        }
        var chosen = open[random.Next(open.Count)];
        return new SampleAction(kind, chosen.CompanyId, isAboutLead ? chosen.Id : null, comment, at);
    }

    private static DateTime MondayOf(DateTime day) => day.Date.AddDays(-(((int)day.DayOfWeek + 6) % 7));
}
