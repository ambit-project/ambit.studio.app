using System.Text.Json;
using System.Text.Json.Nodes;
using ModelContextProtocol.Protocol;
using Studio.Mcp.Services;

namespace Studio.Mcp.Tools;

/// <summary>Makes tools of a description of an API. A new procedure with the mark becomes a tool without a change here.</summary>
internal static class ToolReader
{
    public static IReadOnlyList<ServiceTool> Read(ServiceModule module, string description)
    {
        var document = JsonNode.Parse(description)!;
        return
        [
            .. document["paths"]!
                .AsObject()
                .SelectMany(path => path.Value!.AsObject().Select(one => (Path: path.Key, Method: one.Key, one.Value)))
                .Where(one => one.Value!["x-tool"]?.GetValue<bool>() is true)
                .Select(one => ToTool(module, document, one.Path, one.Method == "get", one.Value!)),
        ];
    }

    private static ServiceTool ToTool(
        ServiceModule module,
        JsonNode document,
        string path,
        bool isReading,
        JsonNode operation
    )
    {
        var schema = isReading ? OfParameters(operation) : OfBody(document, operation);
        return new ServiceTool(
            module,
            path,
            isReading,
            new Tool
            {
                Name = operation["operationId"]!.GetValue<string>(),
                Description = operation["description"]!.GetValue<string>(),
                InputSchema = JsonSerializer.SerializeToElement(schema),
                Annotations = new ToolAnnotations
                {
                    ReadOnlyHint = isReading,
                    // Nothing that deletes is a tool. A client asks the person before any change anyway.
                    DestructiveHint = false,
                    OpenWorldHint = false,
                },
            }
        );
    }

    private static JsonObject OfParameters(JsonNode operation)
    {
        var properties = new JsonObject();
        var required = new JsonArray();
        foreach (var parameter in operation["parameters"]?.AsArray() ?? [])
        {
            var name = parameter!["name"]!.GetValue<string>();
            var schema = parameter["schema"]!.DeepClone().AsObject();
            if (parameter["description"] is { } description)
            {
                schema["description"] = description.DeepClone();
            }
            if (name == Rows.Parameter)
            {
                schema["default"] = Rows.Default;
                schema["maximum"] = Rows.Max;
            }
            if (parameter["required"]?.GetValue<bool>() is true)
            {
                required.Add(name);
            }
            properties[name] = schema;
        }
        return new JsonObject
        {
            ["type"] = "object",
            ["properties"] = properties,
            ["required"] = required,
            ["additionalProperties"] = false,
        };
    }

    /// <summary>A procedure without parameters has no body.</summary>
    private static JsonObject OfBody(JsonNode document, JsonNode operation) =>
        operation["requestBody"]?["content"]?["application/json"]?["schema"] is { } schema
            ? WithoutReferences(document, schema).AsObject()
            : new JsonObject { ["type"] = "object", ["additionalProperties"] = false };

    /// <summary>A tool stands alone, so what the document names once has to be written in place.</summary>
    private static JsonNode WithoutReferences(JsonNode document, JsonNode node) =>
        node switch
        {
            JsonObject one when one["$ref"]?.GetValue<string>() is { } reference => WithoutReferences(
                document,
                document["components"]!["schemas"]![reference[(reference.LastIndexOf('/') + 1)..]]!
            ),
            JsonObject one => new JsonObject(
                one.Select(pair =>
                    KeyValuePair.Create(pair.Key, pair.Value is null ? null : WithoutReferences(document, pair.Value))
                )
            ),
            JsonArray many => new JsonArray([
                .. many.Select(item => item is null ? null : WithoutReferences(document, item)),
            ]),
            _ => node.DeepClone(),
        };
}
