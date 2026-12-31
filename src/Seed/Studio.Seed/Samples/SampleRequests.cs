using Studio.Seed.Steps;

namespace Studio.Seed.Samples;

/// <summary>One step of a request, with what the person wrote. The step is the name of its procedure.</summary>
internal sealed record RequestStep(string Name, int DaysAgo, string? Text = null);

/// <summary>What sales wants from marketing, and what happened with it. A campaign has no channel.</summary>
internal sealed record SampleRequest(
    SamplePerson OrderedBy,
    string? Channel,
    string Title,
    string Description,
    int DueIn,
    int DaysAgo,
    RequestStep[] Steps
)
{
    /// <summary>Where it was published. Added on the day when it was accepted.</summary>
    public (string Address, string Label)? Link { get; init; }
}

/// <summary>
/// Requests in every state, and one that is late. There are at least three days between the steps, because a step from a
/// weekend goes to Monday.
/// </summary>
internal static class SampleRequests
{
    public static readonly SampleRequest[] All =
    [
        new(
            AccountsSeed.Sales[0],
            "linkedin",
            "How a shop moved to the cloud in one weekend",
            "For owners of small shops who still have their own server.\n\nThe facts are here: https://example.com/shop-in-the-cloud",
            DueIn: -12,
            DaysAgo: 40,
            [
                new("take", 36),
                new("submit", 32, "We moved a shop to the cloud. It works faster now."),
                new("return", 28, "Good start. Say how long it took, and add the link."),
                new(
                    "submit",
                    24,
                    "Friday evening: the last order on the old server.\nMonday morning: the first one in the cloud.\n\nhttps://example.com/shop-in-the-cloud"
                ),
                new("accept", 20),
            ]
        )
        {
            Link = ("https://example.com/posts/shop-in-the-cloud", "Post on LinkedIn"),
        },
        new(
            AccountsSeed.Manager,
            null,
            "Spring campaign for small hotels",
            "Hotels choose a booking system before the summer. We need a page, three posts and a mail.",
            DueIn: 45,
            DaysAgo: 15,
            [new("take", 10)]
        ),
        new(
            AccountsSeed.Sales[1],
            "facebook",
            "Free check of backups",
            "Ten companies can have their backups checked for free this month.",
            DueIn: 6,
            DaysAgo: 14,
            [
                new("take", 9),
                new(
                    "submit",
                    4,
                    "When did you last try to open your backup?\n\nWe will check it for you, for free. The first ten companies: https://example.com/backup"
                ),
            ]
        ),
        new(
            AccountsSeed.Sales[2],
            "instagram",
            "Pictures from the workshop with clients",
            "Three pictures and one sentence. The clients have agreed.",
            DueIn: -2,
            DaysAgo: 12,
            [new("take", 7)]
        ),
        new(
            AccountsSeed.Sales[0],
            "linkedin",
            "Why a domain has to be renewed in time",
            "Two clients asked about it this week. Simple words, without names.",
            DueIn: 10,
            DaysAgo: 5,
            []
        ),
        new(
            AccountsSeed.Sales[1],
            null,
            "Autumn campaign for warehouses",
            "For companies that count their goods in a spreadsheet.",
            DueIn: 60,
            DaysAgo: 4,
            []
        ),
        new(
            AccountsSeed.Sales[2],
            "other",
            "Advertisement in a local newspaper",
            "Half a page. The newspaper has closed, so it is not needed any more.",
            DueIn: 3,
            DaysAgo: 25,
            [new("cancel", 18)]
        ),
    ];
}
