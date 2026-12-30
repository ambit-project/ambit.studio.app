using System.Text.Json;
using App.SqlContract.Catalog;
using App.SqlContract.Problems;
using App.SqlContract.Values;
using Microsoft.AspNetCore.Http;
using Npgsql;

namespace App.SqlContract.Endpoints;

/// <summary>A procedure, with its parameters in the body. What it returns is the answer.</summary>
internal sealed class ProcedureEndpoint(ContractObject procedure)
{
    private readonly List<(string, PgType)> _outputs =
    [
        .. procedure
            .Parameters.Where(parameter => parameter.IsOutput)
            .Select(parameter => (parameter.JsonName, parameter.Type)),
    ];

    private readonly HashSet<string> _inputs =
    [
        .. procedure.Parameters.Where(parameter => parameter.IsInput).Select(parameter => parameter.JsonName),
    ];

    public async Task<ContractCall> PrepareAsync(HttpRequest request, CancellationToken cancellationToken)
    {
        using var body = await ReadBodyAsync(request, cancellationToken);
        if (body.RootElement.ValueKind != JsonValueKind.Object)
        {
            throw new InvalidRequestException(null, "Expected a JSON object.");
        }
        foreach (var property in body.RootElement.EnumerateObject())
        {
            if (!_inputs.Contains(property.Name))
            {
                throw new InvalidRequestException(property.Name, "Unknown field.");
            }
        }

        var command = new NpgsqlCommand();
        // By name, so a change of the order in the procedure does not move the values.
        command.CommandText = $"call {procedure.SqlName}({string.Join(", ", Arguments(command, body.RootElement))})";
        return new(command, IsReadOnly: false, async (row, json, cancellation) =>
        {
            if (_outputs.Count == 0)
            {
                return StatusCodes.Status204NoContent;
            }
            await row.ReadAsync(cancellation);
            json.WriteRow(row, _outputs);
            return StatusCodes.Status200OK;
        });
    }

    private IEnumerable<string> Arguments(NpgsqlCommand command, JsonElement body)
    {
        foreach (var parameter in procedure.Parameters)
        {
            var name = Naming.Quote(parameter.Name);
            if (!parameter.IsInput)
            {
                // The call needs something in this place, and does not look at it.
                yield return $"{name} => null";
            }
            else if (body.TryGetProperty(parameter.JsonName, out var json))
            {
                yield return $"{name} => {command.Add(parameter.Type, parameter.Type.Read(json, parameter.JsonName))}";
            }
            else if (parameter.IsRequired)
            {
                // The procedure knows what to say when something is missing.
                yield return $"{name} => {command.Add(parameter.Type, null)}";
            }
        }
    }

    private static async Task<JsonDocument> ReadBodyAsync(HttpRequest request, CancellationToken cancellationToken)
    {
        if (request.ContentLength == 0)
        {
            return JsonDocument.Parse("{}");
        }
        try
        {
            return await JsonDocument.ParseAsync(
                request.Body,
                new JsonDocumentOptions { AllowDuplicateProperties = false },
                cancellationToken
            );
        }
        catch (JsonException)
        {
            throw new InvalidRequestException(null, "The request is not correct JSON.");
        }
    }
}
