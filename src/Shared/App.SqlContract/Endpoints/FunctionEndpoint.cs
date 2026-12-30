using App.SqlContract.Catalog;
using App.SqlContract.Problems;
using App.SqlContract.Values;
using Microsoft.AspNetCore.Http;
using Npgsql;
using NpgsqlTypes;

namespace App.SqlContract.Endpoints;

/// <summary>A function that returns a table, with its parameters in the address.</summary>
internal sealed class FunctionEndpoint(ContractObject function, SqlContractOptions options)
{
    private readonly HashSet<string> _known = [.. function.Parameters.Select(parameter => parameter.JsonName)];

    public ContractCall Prepare(HttpRequest request)
    {
        var query = new QueryValues(request.Query, _known);
        var command = new NpgsqlCommand();
        List<string> arguments = [];
        foreach (var parameter in function.Parameters)
        {
            var text = query[parameter.JsonName];
            // Only a text can be empty on purpose.
            if (text is null || (text == "" && !parameter.Type.IsText))
            {
                if (parameter.IsRequired)
                {
                    throw new InvalidRequestException(parameter.JsonName, "This is required.");
                }
                continue;
            }
            var value = parameter.Type.Parse(text, parameter.JsonName);
            arguments.Add($"{Naming.Quote(parameter.Name)} => {command.Add(parameter.Type, value)}");
        }
        command.CommandText = $"""
            select {string.Join(", ", function.Columns.Select(column => Naming.Quote(column.Name)))}
            from {function.SqlName}({string.Join(", ", arguments)})
            limit {command.Add(NpgsqlDbType.Integer, options.MaxFunctionRows + 1)}
            """;
        return Rows.Read(command, function, options.MaxFunctionRows);
    }
}
