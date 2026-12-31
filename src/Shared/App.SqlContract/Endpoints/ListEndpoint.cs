using App.SqlContract.Catalog;
using App.SqlContract.Problems;
using App.SqlContract.Values;
using Microsoft.AspNetCore.Http;
using Npgsql;
using NpgsqlTypes;

namespace App.SqlContract.Endpoints;

/// <summary>A view as a list, with filters, sorting and pages.</summary>
internal sealed class ListEndpoint(ContractObject view, SqlContractOptions options)
{
    private readonly HashSet<string> _known =
    [
        "page",
        "pageSize",
        "after",
        "sort",
        "desc",
        .. view.Filters.Select(filter => filter.Key),
    ];

    public ContractCall Prepare(HttpRequest request)
    {
        var query = new QueryValues(request.Query, _known);
        var command = new NpgsqlCommand();
        List<string> conditions = [];
        foreach (var filter in view.Filters)
        {
            // An emptied field of a form is not a filter.
            if (query[filter.Key]?.Trim() is { Length: > 0 } text)
            {
                conditions.Add(ToCondition(command, filter, text));
            }
        }

        var sort = SortBy(query["sort"]);
        var descending = query.Flag("desc");
        var page = query.Number("page", 1, int.MaxValue);
        var size = query.Number("pageSize", options.DefaultPageSize, options.MaxPageSize);
        if (query["after"] is { Length: > 0 } after)
        {
            if (view.Id is null || page > 1)
            {
                throw new InvalidRequestException(
                    "after",
                    view.Id is null ? "Use page for this list." : "Use after or page."
                );
            }
            conditions.Add(PageCursor.Read(after, sort, descending).ToCondition(command, sort, view.Id));
        }

        // The identifier makes the order certain, so pages do not overlap. One that is a number goes the same way as the
        // rest, because it says what was first, and an index of both can be used.
        var id = view.Id ?? view.Sortable.FirstOrDefault(column => column.Name == "id");
        var way = view.Id is null && descending ? " desc" : "";
        var tie = id is null || id == sort ? "" : $", {Naming.Quote(id.Name)}{way}";
        command.CommandText = $"""
            select {string.Join(", ", view.Columns.Select(column => Naming.Quote(column.Name)))} from {view.SqlName}
            {(conditions.Count > 0 ? $"where {string.Join(" and ", conditions)}" : "")}
            order by {Naming.Quote(sort.Name)} {(descending ? "desc" : "asc")}{tie}
            limit {command.Add(NpgsqlDbType.Integer, size + 1)} offset {command.Add(
                NpgsqlDbType.Bigint,
                (page - 1L) * size
            )}
            """;
        return Rows.Read(
            command,
            view,
            size,
            view.Id is null ? null : row => PageCursor.Write(row, view, sort, descending)
        );
    }

    private ContractColumn SortBy(string? name) =>
        name is null or ""
            ? view.Id ?? view.Sortable[0]
            : view.Sortable.FirstOrDefault(column => column.JsonName == name)
                ?? throw new InvalidRequestException("sort", "The list cannot be sorted by this.");

    private static string ToCondition(NpgsqlCommand command, ListFilter filter, string text)
    {
        var column = Naming.Quote(filter.Columns[0].Name);
        return filter.Kind switch
        {
            FilterKind.Equal => $"{column} = {command.Add(filter.Type, filter.Type.Parse(text, filter.Key))}",
            FilterKind.From => $"{column} >= {command.Add(filter.Type, filter.Type.Parse(text, filter.Key))}",
            FilterKind.Before => $"{column} < {command.Add(filter.Type, filter.Type.Parse(text, filter.Key))}",
            FilterKind.AnyOf => $"{column} = any ({AddList(command, filter, text)})",
            FilterKind.Contains => Contains(command, filter, text),
            _ => throw new ArgumentOutOfRangeException(nameof(filter), filter.Kind, null),
        };
    }

    private static string AddList(NpgsqlCommand command, ListFilter filter, string text)
    {
        var values = text.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        return values.Length <= ListFilter.MaxValues
            ? command.Add(
                new PgType(filter.Type.Name, Element: filter.Type),
                filter.Type.ToArray([.. values.Select(value => filter.Type.Parse(value, filter.Key))])
            )
            : throw new InvalidRequestException(filter.Key, $"At most {ListFilter.MaxValues} values.");
    }

    private static string Contains(NpgsqlCommand command, ListFilter filter, string text)
    {
        if (text.Length > ListFilter.MaxTextLength)
        {
            throw new InvalidRequestException(filter.Key, $"At most {ListFilter.MaxTextLength} characters.");
        }
        // % and _ typed by a person are only characters.
        var pattern = text.Replace("\\", @"\\", StringComparison.Ordinal)
            .Replace("%", "\\%", StringComparison.Ordinal)
            .Replace("_", "\\_", StringComparison.Ordinal);
        var parameter = command.Add(NpgsqlDbType.Text, $"%{pattern}%");
        return $"({string.Join(" or ", filter.Columns.Select(column => $"{Naming.Quote(column.Name)} ilike {parameter}"))})";
    }
}
