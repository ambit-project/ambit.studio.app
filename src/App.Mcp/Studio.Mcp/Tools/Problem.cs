using System.Text.Json;
using Studio.Mcp.Services;

namespace Studio.Mcp.Tools;

/// <summary>The part of a refusal that helps to do better the next time.</summary>
internal static class Problem
{
    private sealed record Refusal(string? Detail, string? DbError, IReadOnlyDictionary<string, string[]>? Errors);

    public static string ToSentence(ServiceAnswer answer)
    {
        if (Read(answer.Text) is not { Detail: { } detail } refusal)
        {
            return $"The service refused with the status {answer.Status}.";
        }
        var fields = refusal.Errors is { Count: > 0 } errors ? $" Field: {string.Join(", ", errors.Keys)}." : "";
        return $"{detail}{fields}{(refusal.DbError is { } code ? $" Code: {code}." : "")}";
    }

    private static Refusal? Read(string text)
    {
        try
        {
            return JsonSerializer.Deserialize<Refusal>(text, JsonSerializerOptions.Web);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
