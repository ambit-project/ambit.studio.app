using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using App.SqlContract.Catalog;

namespace App.SqlContract.OpenApi;

/// <summary>
/// The OpenAPI document, written from the same contract as the endpoints. The same contract gives the same text in every
/// database, so a file in a repository can be compared with it.
/// </summary>
internal static class ContractDescription
{
    private const string OneRow = "_get";

    private static readonly JsonSerializerOptions Format = new()
    {
        WriteIndented = true,
        NewLine = "\n",
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    public static string Write(IReadOnlyList<ContractObject> objects, SqlContractOptions options, string? title = null)
    {
        var paths = new JsonObject();
        var schemas = new JsonObject { ["Problem"] = JsonSchemas.Problem() };
        foreach (var found in objects)
        {
            var name = Naming.Pascal(found.Module.Name) + Naming.Pascal(found.Name);
            switch (found.Kind)
            {
                case ContractKind.View:
                    schemas[$"{name}Row"] = Row(found);
                    schemas[$"{name}Page"] = JsonSchemas.Page($"{name}Row", hasCursor: found.Id is not null);
                    paths[found.Path] = Get(found, "_list", ListParameters(found, options), $"{name}Page");
                    if (found.Id is { } id)
                    {
                        var address = Parameter("id", JsonSchemas.Of(id.Type, false), isRequired: true, place: "path");
                        paths[$"{found.Path}/{{id}}"] = Get(found, OneRow, [address], $"{name}Row", 404);
                    }
                    break;
                case ContractKind.Function:
                    schemas[$"{name}Row"] = Row(found);
                    schemas[$"{name}Result"] = JsonSchemas.Page($"{name}Row", hasCursor: false);
                    paths[found.Path] = Get(
                        found,
                        "",
                        found.Parameters.Select(parameter =>
                            Parameter(parameter.JsonName, JsonSchemas.Of(parameter.Type, false), parameter.IsRequired)
                        ),
                        $"{name}Result"
                    );
                    break;
                case ContractKind.Procedure:
                    schemas[$"{name}Request"] = Request(found);
                    var hasResult = found.Parameters.Any(parameter => parameter.IsOutput);
                    if (hasResult)
                    {
                        schemas[$"{name}Result"] = Result(found);
                    }
                    paths[found.Path] = Post(found, $"{name}Request", hasResult ? $"{name}Result" : null);
                    break;
            }
        }
        var document = new JsonObject
        {
            ["openapi"] = "3.1.1",
            ["info"] = new JsonObject { ["title"] = title ?? options.Title, ["version"] = "1" },
            ["paths"] = paths,
            ["components"] = new JsonObject { ["schemas"] = schemas },
        };
        return document.ToJsonString(Format);
    }

    private static JsonObject Row(ContractObject found) =>
        JsonSchemas.Object(
            found.Columns.Select(column => (column.JsonName, JsonSchemas.Of(column.Type, column.IsNullable), true))
        );

    /// <summary>Required means that it has to be sent. Whether it may be null, only the procedure knows.</summary>
    private static JsonObject Request(ContractObject found) =>
        JsonSchemas.Object(
            found
                .Parameters.Where(parameter => parameter.IsInput)
                .Select(parameter => (parameter.JsonName, JsonSchemas.Of(parameter.Type, true), parameter.IsRequired))
        );

    private static JsonObject Result(ContractObject found) =>
        JsonSchemas.Object(
            found
                .Parameters.Where(parameter => parameter.IsOutput)
                .Select(parameter => (parameter.JsonName, JsonSchemas.Of(parameter.Type, true), true))
        );

    private static JsonObject Get(
        ContractObject found,
        string suffix,
        IEnumerable<JsonObject> parameters,
        string result,
        params int[] more
    )
    {
        var operation = Operation(found, suffix, result, [400, 401, 403, .. more, 503]);
        operation["parameters"] = new JsonArray([.. parameters]);
        return new() { ["get"] = operation };
    }

    private static JsonObject Post(ContractObject found, string request, string? result)
    {
        var operation = Operation(found, "", result, [400, 401, 403, 404, 409, 503]);
        operation["requestBody"] = new JsonObject
        {
            ["required"] = true,
            ["content"] = Content("application/json", request),
        };
        return new() { ["post"] = operation };
    }

    private static JsonObject Operation(ContractObject found, string suffix, string? result, int[] refusals)
    {
        var responses = new JsonObject
        {
            [result is null ? "204" : "200"] = result is null
                ? new JsonObject { ["description"] = "Done" }
                : new JsonObject { ["description"] = "OK", ["content"] = Content("application/json", result) },
        };
        foreach (var status in refusals)
        {
            responses[$"{status}"] = new JsonObject
            {
                ["description"] = Describe(status),
                ["content"] = Content("application/problem+json", "Problem"),
            };
        }
        var operation = new JsonObject
        {
            ["operationId"] = found.OperationId + suffix,
            ["tags"] = new JsonArray(found.Module.Name),
            ["summary"] = $"{found.Kind} {found.Module.Schema}.{found.Name}",
        };
        if (found.Description is not null)
        {
            operation["description"] = found.Description;
        }
        // The list can find one row by its id, so the address of the row would be a second tool for the same thing.
        if (found.IsTool && suffix != OneRow)
        {
            operation["x-tool"] = true;
        }
        operation["responses"] = responses;
        return operation;
    }

    private static string Describe(int status) =>
        status switch
        {
            400 => "The request is not correct",
            401 => "Not signed in",
            403 => "Not allowed",
            404 => "Not found",
            409 => "In conflict with the current state",
            _ => "Try again in a moment",
        };

    private static IEnumerable<JsonObject> ListParameters(ContractObject view, SqlContractOptions options)
    {
        yield return Parameter("page", Integer(1, null));
        yield return Parameter("pageSize", Integer(options.DefaultPageSize, options.MaxPageSize));
        if (view.Id is not null)
        {
            yield return Parameter(
                "after",
                new() { ["type"] = "string" },
                description: "Instead of page: next of the previous answer, with the same sort and desc."
            );
        }
        yield return Parameter(
            "sort",
            new()
            {
                ["type"] = "string",
                ["enum"] = new JsonArray([.. view.Sortable.Select(column => (JsonNode)column.JsonName)]),
            }
        );
        yield return Parameter("desc", new() { ["type"] = "boolean" });
        foreach (var filter in view.Filters)
        {
            yield return Filter(filter);
        }
    }

    private static JsonObject Filter(ListFilter filter) =>
        filter.Kind switch
        {
            FilterKind.AnyOf => Parameter(
                filter.Key,
                new() { ["type"] = "string" },
                description: $"Any of the values, at most {ListFilter.MaxValues}, with commas between."
            ),
            FilterKind.Contains => Parameter(
                filter.Key,
                new() { ["type"] = "string", ["maxLength"] = ListFilter.MaxTextLength },
                description: $"A part of: {string.Join(", ", filter.Columns.Select(column => column.JsonName))}."
            ),
            FilterKind.From => Parameter(filter.Key, JsonSchemas.Of(filter.Type, false), description: "This or later."),
            FilterKind.Before => Parameter(filter.Key, JsonSchemas.Of(filter.Type, false), description: "Before this."),
            _ => Parameter(filter.Key, JsonSchemas.Of(filter.Type, false)),
        };

    private static JsonObject Integer(int byDefault, int? max)
    {
        var schema = new JsonObject
        {
            ["type"] = "integer",
            ["minimum"] = 1,
            ["default"] = byDefault,
        };
        if (max is not null)
        {
            schema["maximum"] = max;
        }
        return schema;
    }

    private static JsonObject Parameter(
        string name,
        JsonObject schema,
        bool isRequired = false,
        string place = "query",
        string? description = null
    )
    {
        var parameter = new JsonObject { ["name"] = name, ["in"] = place };
        if (isRequired)
        {
            parameter["required"] = true;
        }
        if (description is not null)
        {
            parameter["description"] = description;
        }
        parameter["schema"] = schema;
        return parameter;
    }

    private static JsonObject Content(string type, string schema) =>
        new() { [type] = new JsonObject { ["schema"] = JsonSchemas.Reference(schema) } };
}
