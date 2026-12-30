namespace Studio.Seed.Samples;

/// <summary>How the sample clients pay.</summary>
internal static class SampleBilling
{
    /// <summary>Invoices are made at the end of each of the last months. The present one still waits.</summary>
    public const int Months = 8;

    /// <summary>Counted from the day when an invoice is due. Without a number it is not paid.</summary>
    private static readonly int?[] PaidAfter = [-6, 0, -2, 11, null, -9, 3, 24];

    /// <summary>This one was too high, so it has a correction. The client pays it as if nothing had happened.</summary>
    public const int Corrected = 3;

    public static int? DaysToPay(int invoice) => PaidAfter[invoice % PaidAfter.Length];

    /// <summary>Some pay only half at first.</summary>
    public static decimal Share(int invoice) => invoice % 9 == 6 ? 0.5m : 1m;

    /// <summary>A few clients have agreed on more time.</summary>
    public static int PaymentDays(int client) => client % 5 == 1 ? 30 : 14;
}
