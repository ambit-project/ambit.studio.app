namespace Studio.Jobs.Worker.Offers;

/// <summary>The same as in the CRM, which gives these files to people.</summary>
internal static class FilePaths
{
    public static string Offer(Guid documentId) => $"offers/{documentId}";

    public static string Logo(Guid key) => $"logos/{key}";
}
