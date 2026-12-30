using System.Text.Json;
using App.SqlContract.Catalog;
using App.SqlContract.Values;
using Microsoft.AspNetCore.Http;
using Npgsql;

namespace App.SqlContract.Endpoints;

internal static class Rows
{
    /// <summary>
    /// The command asks for one row more than the limit, to know whether there is anything more without counting.
    /// </summary>
    public static ContractCall Read(
        NpgsqlCommand command,
        ContractObject source,
        int limit,
        Func<NpgsqlDataReader, string>? writeCursor = null
    )
    {
        var columns = Columns(source);
        return new(command, IsReadOnly: true, AnswerAsync);

        async Task<int> AnswerAsync(NpgsqlDataReader row, Utf8JsonWriter json, CancellationToken cancellationToken)
        {
            var count = 0;
            var hasMore = false;
            string? cursor = null;
            json.WriteStartObject();
            json.WriteStartArray("items");
            while (await row.ReadAsync(cancellationToken))
            {
                if (count == limit)
                {
                    hasMore = true;
                    break;
                }
                json.WriteRow(row, columns);
                if (++count == limit)
                {
                    cursor = writeCursor?.Invoke(row);
                }
            }
            json.WriteEndArray();
            json.WriteBoolean("hasMore", hasMore);
            if (writeCursor is not null)
            {
                json.WriteString("next", hasMore ? cursor : null);
            }
            json.WriteEndObject();
            return StatusCodes.Status200OK;
        }
    }

    public static List<(string Name, PgType Type)> Columns(ContractObject source) =>
        [.. source.Columns.Select(column => (column.JsonName, column.Type))];
}
