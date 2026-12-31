using System.Text.Json.Nodes;

namespace Studio.Mcp.Tools;

/// <summary>
/// How much an agent gets at once. It pays for each row, and it asks for as many as it may, so the limit is here and not only in
/// the description.
/// </summary>
internal static class Rows
{
    public const string Parameter = "pageSize";
    public const int Default = 20;
    public const int Max = 50;

    /// <summary>What is not a number goes to the service, which says what is wrong with it.</summary>
    public static string Limited(string? asked) =>
        asked is null ? $"{Default}"
        : int.TryParse(asked, out var rows) && rows > Max ? $"{Max}"
        : asked;

    /// <summary>A function has no pages, so the rest is cut off, and the answer says so.</summary>
    public static string Cut(string answer)
    {
        if (JsonNode.Parse(answer) is not JsonObject result || result["items"] is not JsonArray { Count: > Max } rows)
        {
            return answer;
        }
        rows.RemoveRange(Max, rows.Count - Max);
        result["hasMore"] = true;
        return result.ToJsonString();
    }
}
