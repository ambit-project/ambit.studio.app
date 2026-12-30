using System.Text.Json;
using App.SqlContract.Catalog;
using App.SqlContract.Problems;

namespace App.SqlContract.Values;

/// <summary>
/// An object as the text that PostgreSQL reads as a composite type: ("a","b",). An empty place without quotes is null. Npgsql
/// would need a class for each type, and there is none.
/// </summary>
internal static class CompositeText
{
    public static string WriteArray(JsonElement json, CompositeType type, string field)
    {
        if (json.ValueKind != JsonValueKind.Array)
        {
            throw new InvalidRequestException(field, "Expected a list of objects.");
        }
        return $"{{{string.Join(',', json.EnumerateArray().Select((item, i) => Quote(Write(item, type, $"{field}[{i}]"))))}}}";
    }

    public static string Write(JsonElement json, CompositeType type, string field)
    {
        if (json.ValueKind != JsonValueKind.Object)
        {
            throw new InvalidRequestException(field, "Expected an object.");
        }
        foreach (var property in json.EnumerateObject())
        {
            if (type.Attributes.All(attribute => attribute.JsonName != property.Name))
            {
                throw new InvalidRequestException($"{field}.{property.Name}", "Unknown field.");
            }
        }
        return $"({string.Join(',', type.Attributes.Select(WriteAttribute))})";

        string WriteAttribute(ContractColumn attribute) =>
            json.TryGetProperty(attribute.JsonName, out var value)
            && attribute.Type.Read(value, $"{field}.{attribute.JsonName}") is { } read
                ? Quote(Scalar.Write(read))
                : "";
    }

    private static string Quote(string text) =>
        $"\"{text.Replace("\\", @"\\", StringComparison.Ordinal).Replace("\"", "\\\"", StringComparison.Ordinal)}\"";
}
