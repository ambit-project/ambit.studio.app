using Studio.Seed.Steps;

namespace Studio.Seed.Samples;

internal sealed record StageMove(string Stage, DateTime At);

/// <summary>A lead with its whole story. The moves are in the order of time.</summary>
internal sealed record SampleLead(
    int Company,
    SamplePerson Owner,
    string Title,
    decimal Value,
    string Currency,
    DateTime Created,
    StageMove[] Moves,
    DateTime? NextStep
)
{
    public bool IsWon => Moves is [.., { Stage: "won" }];
    public DateTime Last => Moves is [.., var last] ? last.At : Created;
}

/// <summary>
/// A year and a half of selling: it grows, August is weak, and one person has a month without a sale. The same numbers each
/// time, only the dates move with the day of the run.
/// </summary>
internal static class SampleLeads
{
    private const int Months = 18;
    private const int MonthWithoutSale = 5;
    private const int Open = 60;

    private static readonly (string Title, int From, int To)[] Work =
    [
        ("New website", 8, 30),
        ("Online shop", 25, 90),
        ("Warehouse application", 40, 150),
        ("Moving to the cloud", 10, 45),
        ("Hosting and domains", 1, 4),
        ("IT support for a year", 12, 48),
        ("Backup and monitoring", 3, 12),
    ];

    public static List<SampleLead> Make(DateTime now)
    {
        // Not for secrets: the sample has to be the same each time.
        var random = new Random(2027);
        var leads = new List<SampleLead>();
        for (var ago = Months - 1; ago >= 0; ago--)
        {
            var month = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc).AddMonths(-ago);
            var sales = 6 + (Months - ago) / 2;
            sales = month.Month == 8 ? sales / 3 : sales;
            for (var i = 0; i < sales; i++)
            {
                leads.Add(Closed(random, month, now, "won", ago == MonthWithoutSale));
            }
            for (var i = 0; i < 8; i++)
            {
                leads.Add(Closed(random, month, now, "lost", false));
            }
        }
        for (var i = 0; i < Open; i++)
        {
            leads.Add(StillOpen(random, now));
        }
        return leads;
    }

    private static SampleLead Closed(Random random, DateTime month, DateTime now, string stage, bool withoutLast)
    {
        var end = month.AddMonths(1) < now ? month.AddMonths(1) : now;
        // Far enough from midnight to be the same month in Poland.
        var closed = month.AddHours(3) + (end - month).Subtract(TimeSpan.FromHours(6)) * random.NextDouble();
        closed = closed < now ? closed : now.AddMinutes(-1);
        var created = closed.AddDays(-random.Next(10, 60));
        var step = (closed - created) / 3;
        var owner = AccountsSeed.Sales[random.Next(AccountsSeed.Sales.Length - (withoutLast ? 1 : 0))];
        return Lead(
            random,
            owner,
            created,
            [new("contacted", created + step), new("offer", created + step * 2), new(stage, closed)],
            null
        );
    }

    private static SampleLead StillOpen(Random random, DateTime now)
    {
        var created = now.AddDays(-random.Next(5, 60)).AddMinutes(-random.Next(1, 600));
        var step = (now - created) / 3;
        StageMove[] moves = [new("contacted", created + step), new("offer", created + step * 2)];
        DateTime? next = random.Next(100) switch
        {
            < 15 => null,
            < 30 => AtWork(now.AddDays(-random.Next(1, 14)), random.Next(14)),
            _ => AtWork(now.AddDays(random.Next(0, 28)), random.Next(14)),
        };
        var owner = AccountsSeed.Sales[random.Next(AccountsSeed.Sales.Length)];
        return Lead(random, owner, created, moves[..random.Next(3)], next);
    }

    private static SampleLead Lead(
        Random random,
        SamplePerson owner,
        DateTime created,
        StageMove[] moves,
        DateTime? next
    )
    {
        var (title, from, to) = Work[random.Next(Work.Length)];
        var inEuro = random.Next(10) == 0;
        var value = random.Next(from * 2, to * 2) * 500m;
        return new SampleLead(
            random.Next(SampleCompanies.All.Length),
            owner,
            title,
            inEuro ? value / 4 : value,
            inEuro ? "EUR" : "PLN",
            created,
            moves,
            next
        );
    }

    /// <summary>One of the 14 halves of an hour in a working day. From a weekend it goes to Monday.</summary>
    public static DateTime AtWork(DateTime day, int half) =>
        (
            day.DayOfWeek switch
            {
                DayOfWeek.Saturday => day.Date.AddDays(2),
                DayOfWeek.Sunday => day.Date.AddDays(1),
                _ => day.Date,
            }
        ).AddMinutes(7 * 60 + 30 * half);
}
