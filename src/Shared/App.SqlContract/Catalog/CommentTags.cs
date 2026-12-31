namespace App.SqlContract.Catalog;

/// <summary>Words with @ in a comment of the database say what to do with an object. The rest is for people.</summary>
internal static class CommentTags
{
    private static readonly char[] Separators = [' ', ',', '\n', '\r', '\t'];

    public static bool Has(string? comment, string tag) =>
        comment?.Split(Separators).Contains(tag, StringComparer.Ordinal) ?? false;

    /// <summary>The comment in one line and without the tag, or nothing when no words are left.</summary>
    public static string? TextWithout(string? comment, string tag)
    {
        var words = comment?.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Where(word => word != tag);
        return words is null || string.Join(' ', words) is not { Length: > 0 } text ? null : text;
    }
}
