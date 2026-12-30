using System.Text.Json.Nodes;
using App.SqlContract.Catalog;
using App.SqlContract.Values;

namespace App.SqlContract.OpenApi;

/// <summary>JSON Schema of types and of the objects made of them.</summary>
internal static class JsonSchemas
{
    public static JsonObject Of(PgType type, bool isNullable)
    {
        if (type.Element is { } element)
        {
            return new() { ["type"] = TypeName("array", isNullable), ["items"] = Of(element, isNullable: false) };
        }
        if (type.Composite is { } composite)
        {
            var schema = Object(
                composite.Attributes.Select(attribute =>
                    (attribute.JsonName, Of(attribute.Type, isNullable: true), false)
                )
            );
            schema["type"] = TypeName("object", isNullable);
            return schema;
        }
        var scalar = Scalar.Of(type.Name);
        if (scalar.JsonType == "")
        {
            // Anything.
            return [];
        }
        var result = new JsonObject { ["type"] = TypeName(scalar.JsonType, isNullable) };
        if (scalar.Format is not null)
        {
            result["format"] = scalar.Format;
        }
        if (type.Length > 0)
        {
            result["maxLength"] = type.Length;
        }
        return result;
    }

    public static JsonObject Object(IEnumerable<(string Name, JsonObject Schema, bool IsRequired)> properties)
    {
        var (all, required) = (new JsonObject(), new JsonArray());
        foreach (var (name, schema, isRequired) in properties)
        {
            all[name] = schema;
            if (isRequired)
            {
                required.Add((JsonNode)name);
            }
        }
        var result = new JsonObject
        {
            ["type"] = "object",
            ["properties"] = all,
            ["additionalProperties"] = false,
        };
        if (required.Count > 0)
        {
            result["required"] = required;
        }
        return result;
    }

    /// <summary>A list of rows. The next page is null when there is nothing more.</summary>
    public static JsonObject Page(string row, bool hasCursor) =>
        Object([
            ("items", new() { ["type"] = "array", ["items"] = Reference(row) }, true),
            ("hasMore", new() { ["type"] = "boolean" }, true),
            .. hasCursor
                ? [("next", new() { ["type"] = TypeName("string", true) }, true)]
                : Array.Empty<(string, JsonObject, bool)>(),
        ]);

    public static JsonObject Problem() =>
        Object([
            ("type", new() { ["type"] = "string" }, false),
            ("title", new() { ["type"] = "string" }, false),
            ("status", new() { ["type"] = "integer" }, false),
            ("detail", new() { ["type"] = "string", ["description"] = "For the person." }, false),
            ("dbError", new() { ["type"] = "string", ["description"] = "The code of the refusal, like U1901." }, false),
            (
                "errors",
                new()
                {
                    ["type"] = "object",
                    ["description"] = "The refusals by the name of the field.",
                    ["additionalProperties"] = new JsonObject
                    {
                        ["type"] = "array",
                        ["items"] = new JsonObject { ["type"] = "string" },
                    },
                },
                false
            ),
            ("traceId", new() { ["type"] = "string" }, false),
        ]);

    public static JsonObject Reference(string name) => new() { ["$ref"] = $"#/components/schemas/{name}" };

    private static JsonNode TypeName(string name, bool isNullable) =>
        isNullable ? new JsonArray(name, "null") : JsonValue.Create(name);
}
