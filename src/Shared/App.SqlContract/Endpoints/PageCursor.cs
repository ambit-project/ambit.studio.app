using System.Buffers.Text;
using System.Text.Json;
using App.SqlContract.Catalog;
using App.SqlContract.Problems;
using App.SqlContract.Values;
using Npgsql;

namespace App.SqlContract.Endpoints;

/// <summary>
/// The place where a page has ended: the last value and the identifier of its row. The next page starts there by an index and
/// does not count the rows before it, and new rows do not move it.
/// </summary>
internal sealed record PageCursor(string Sort, bool Descending, string? Value, Guid Id)
{
    public static string Write(NpgsqlDataReader row, ContractObject view, ContractColumn sort, bool descending)
    {
        var (value, id) = (IndexOf(sort), IndexOf(view.Id!));
        var cursor = new PageCursor(
            sort.JsonName,
            descending,
            row.IsDBNull(value) ? null : Scalar.Write(row.ReadScalar(value, sort.Type)),
            row.GetGuid(id)
        );
        return Base64Url.EncodeToString(JsonSerializer.SerializeToUtf8Bytes(cursor));

        int IndexOf(ContractColumn column) => view.Columns.Index().First(each => each.Item == column).Index;
    }

    public static PageCursor Read(string text, ContractColumn sort, bool descending)
    {
        PageCursor? cursor;
        try
        {
            cursor = JsonSerializer.Deserialize<PageCursor>(Base64Url.DecodeFromChars(text));
        }
        catch (Exception error) when (error is FormatException or JsonException)
        {
            cursor = null;
        }
        return cursor is not null && cursor.Sort == sort.JsonName && cursor.Descending == descending
            ? cursor
            : throw new InvalidRequestException("after", "This is not the end of a page of this list.");
    }

    /// <summary>
    /// The rows after this place. PostgreSQL puts empty values last when it sorts up, and first when it sorts down.
    /// </summary>
    public string ToCondition(NpgsqlCommand command, ContractColumn sort, ContractColumn id)
    {
        var (value, key) = (Naming.Quote(sort.Name), Naming.Quote(id.Name));
        var lastKey = command.Add(id.Type, Id);
        if (sort == id)
        {
            return $"{key} {(Descending ? "<" : ">")} {lastKey}";
        }
        if (Value is null)
        {
            return Descending
                ? $"(({value} is null and {key} > {lastKey}) or {value} is not null)"
                : $"({value} is null and {key} > {lastKey})";
        }
        var last = command.Add(sort.Type, sort.Type.Parse(Value, "after"));
        // The first comparison is a range from which an index can start.
        return Descending
            ? $"({value} <= {last} and ({value} < {last} or {key} > {lastKey}))"
            : $"(({value} >= {last} and ({value} > {last} or {key} > {lastKey})) or {value} is null)";
    }
}
