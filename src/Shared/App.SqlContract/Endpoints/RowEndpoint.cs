using App.SqlContract.Catalog;
using App.SqlContract.Values;
using Microsoft.AspNetCore.Http;
using Npgsql;

namespace App.SqlContract.Endpoints;

/// <summary>One row of a view. A row that the person may not see looks as if it did not exist.</summary>
internal sealed class RowEndpoint(ContractObject view)
{
    private readonly List<(string, PgType)> _columns = Rows.Columns(view);

    public ContractCall Prepare(HttpRequest request)
    {
        var id = (string)request.RouteValues["id"]!;
        var key = view.Id!;
        var command = new NpgsqlCommand();
        command.CommandText = $"""
            select {string.Join(", ", view.Columns.Select(column => Naming.Quote(column.Name)))} from {view.SqlName}
            where {Naming.Quote(key.Name)} = {command.Add(key.Type, key.Type.Parse(id, key.JsonName))}
            """;
        return new(command, IsReadOnly: true, async (row, json, cancellationToken) =>
        {
            if (!await row.ReadAsync(cancellationToken))
            {
                return StatusCodes.Status404NotFound;
            }
            json.WriteRow(row, _columns);
            return StatusCodes.Status200OK;
        });
    }
}
