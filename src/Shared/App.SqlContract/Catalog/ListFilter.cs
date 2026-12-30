namespace App.SqlContract.Catalog;

internal enum FilterKind
{
    Equal,
    AnyOf,
    From,
    Before,
    Contains,
}

/// <summary>One parameter of a list. The endpoint and the description of the API are made from the same filters.</summary>
internal sealed record ListFilter(string Key, FilterKind Kind, IReadOnlyList<ContractColumn> Columns)
{
    private const string Search = "q";
    public const int MaxValues = 100;
    public const int MaxTextLength = 100;

    /// <summary>A longer text is something to read and not a code.</summary>
    private const int LongestCode = 100;

    private ListFilter(string key, FilterKind kind, ContractColumn column)
        : this(key, kind, [column]) { }

    public PgType Type => Columns[0].Type;

    public static IReadOnlyList<ListFilter> Of(IReadOnlyList<ContractColumn> columns)
    {
        List<ListFilter> filters =
        [
            .. columns.Where(column => column.Type.IsScalar && !column.IsRowVersion).SelectMany(OfColumn),
        ];
        var searched = columns.Where(column => column.IsSearched).ToList();
        if (searched.Count > 0)
        {
            filters.Add(new(Search, FilterKind.Contains, searched));
        }
        return filters;
    }

    private static IEnumerable<ListFilter> OfColumn(ContractColumn column)
    {
        var (name, type) = (column.JsonName, column.Type);
        var isCode =
            type.Name is "uuid" or "int2" or "int4" or "int8"
            || type is { IsText: true, Length: > 0 and <= LongestCode };
        if (isCode || type.Name is "bool" or "date")
        {
            yield return new(name, FilterKind.Equal, column);
        }
        if (isCode)
        {
            yield return new($"{name}In", FilterKind.AnyOf, column);
        }
        if (type.Name is "date" or "timestamptz" or "numeric" or "int2" or "int4" or "int8")
        {
            yield return new($"{name}From", FilterKind.From, column);
            yield return new($"{name}To", FilterKind.Before, column);
        }
        if (column.HasContains)
        {
            yield return new($"{name}Contains", FilterKind.Contains, column);
        }
    }
}
