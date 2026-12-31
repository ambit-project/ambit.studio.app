using Studio.Seed.Steps;

namespace Studio.Seed.Samples;

/// <summary>
/// One step of a prospect. The step is the name of its procedure. The text is the reason of a rejection, or the name of the
/// company to link.
/// </summary>
internal sealed record ProspectStep(string Name, SamplePerson Person, int DaysAgo, string? Text = null);

/// <summary>A company that pre-sales has found, and what sales did with it.</summary>
internal sealed record SampleProspect(
    string Name,
    string Temperature,
    string? Website,
    string? Note,
    int DaysAgo,
    ProspectStep[] Steps
);

/// <summary>
/// Made up, in every state. There are at least three days between the steps and before today, because a step from a weekend
/// goes to Monday.
/// </summary>
internal static class SampleProspects
{
    public static readonly SampleProspect[] All =
    [
        new(
            "Meble Śliwa",
            "cold",
            null,
            "They look for somebody to take care of their servers.",
            DaysAgo: 24,
            [
                new("take", AccountsSeed.Sales[1], 20),
                // It was in the CRM all the time, only with a longer name.
                new("attach", AccountsSeed.Sales[1], 16, "Meble Śliwa Sp. z o.o."),
            ]
        ),
        new(
            "Pensjonat Pod Mewą",
            "cold",
            "https://pod-mewa.example",
            "Their booking form does not work on a phone.",
            DaysAgo: 21,
            [new("take", AccountsSeed.Sales[1], 17), new("reject", AccountsSeed.Sales[1], 12, "Closed until May.")]
        ),
        new(
            "Piekarnia Pod Dębem",
            "cold",
            null,
            "Four shops and no website.",
            DaysAgo: 18,
            [new("take", AccountsSeed.Sales[2], 14), new("release", AccountsSeed.Sales[2], 7)]
        ),
        new(
            "Hurtownia Rowerów Zębatka",
            "hot",
            "https://zebatka.example",
            "They want to open an online shop before spring, and asked on a forum who can make it.",
            DaysAgo: 13,
            [new("take", AccountsSeed.Sales[0], 8)]
        ),
        new(
            "Studio Tańca Piruet",
            "cold",
            "https://piruet.example",
            null,
            DaysAgo: 10,
            [new("take", AccountsSeed.Sales[2], 6)]
        ),
        new(
            "Palarnia Kawy Wiewiórka",
            "hot",
            "https://wiewiorka.example",
            "They sell only in their own shop, and people ask for deliveries.",
            DaysAgo: 5,
            []
        ),
        new("Pracownia Ceramiki Glinka", "cold", "https://glinka.example", null, DaysAgo: 4, []),
    ];
}
