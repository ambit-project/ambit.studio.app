namespace Studio.Seed.Samples;

/// <summary>The renewal is in days from now, and below zero it is late.</summary>
internal sealed record SampleService(
    string Kind,
    string Name,
    decimal Price,
    string Billing,
    int? RenewsIn = null,
    bool IsDomain = false
);

/// <summary>A project with its whole story. The moves are in the order of time.</summary>
internal sealed record SampleProject(
    int Company,
    string Name,
    DateTime Created,
    int Days,
    StageMove[] Moves,
    SampleService[] Services
);

/// <summary>
/// Projects in every state. The oldest are first, so the codes go with the time. A company that is not a client yet has none.
/// </summary>
internal static class SampleProjects
{
    private const int Count = 32;

    private static readonly (string Name, SampleService[] Services)[] Work =
    [
        ("New website", [Software("Design and pages", 14_000), Domain(10), Cloud("Hosting", 90, 24)]),
        ("Online shop", [Software("Shop", 48_000), Software("Payments and delivery", 12_500), Domain(-5)]),
        ("Warehouse application", [Software("Application", 96_000), It("Training of the team", 4_800, "one_time")]),
        ("Moving to the cloud", [It("Moving the servers", 21_000, "one_time"), Cloud("Virtual machines", 1_450, 12)]),
        ("Care of computers", [It("Help desk", 2_300, "monthly", 3), Cloud("Backup", 320, 6)]),
        ("Company mail", [It("Setting up accounts", 1_900, "one_time"), Domain(45), Cloud("Mailboxes", 260, 19)]),
    ];

    private static readonly string[][] Ways =
    [
        ["active", "done"],
        ["active", "on_hold", "active", "done"],
        ["active", "done"],
        ["cancelled"],
        ["active"],
        ["active", "on_hold"],
        ["active"],
        [],
    ];

    public static SampleProject[] Make(DateTime now) =>
        [
            .. Enumerable
                .Range(0, Count)
                .Select(i =>
                {
                    var (name, services) = Work[i % Work.Length];
                    var created = SampleLeads.AtWork(now.AddDays(-8 * (Count - i) - 3), i % 14);
                    // Those that began long ago are closed, and the last ones only begin.
                    var way = Ways[i < Count / 2 ? i % 4 : 4 + i % 4];
                    var step = (now - created) / (way.Length + 1);
                    return new SampleProject(
                        i * 2,
                        name,
                        created,
                        40 + i * 5,
                        [.. way.Select((status, n) => new StageMove(status, created + step * (n + 1)))],
                        // Each client pays for another day.
                        [.. services.Select(service => service with { RenewsIn = service.RenewsIn + i * 3 })]
                    );
                }),
        ];

    private static SampleService Software(string name, decimal price) => new("software", name, price, "one_time");

    private static SampleService It(string name, decimal price, string billing, int? renewsIn = null) =>
        new("it_service", name, price, billing, renewsIn);

    private static SampleService Cloud(string name, decimal price, int renewsIn) =>
        new("cloud", name, price, "monthly", renewsIn);

    private static SampleService Domain(int renewsIn) =>
        new("domain", "Domain", 79, "yearly", renewsIn, IsDomain: true);
}
