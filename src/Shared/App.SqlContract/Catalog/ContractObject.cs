namespace App.SqlContract.Catalog;

internal enum ContractKind
{
    View,
    Function,
    Procedure,
}

internal sealed record ContractColumn(string Name, PgType Type, bool IsNullable, string? Comment = null)
{
    public string JsonName { get; } = Naming.Camel(Name);

    /// <summary>
    /// Marked with <c>@search</c> in the comment of the column: <c>?q=</c> looks here. Only on request, because it needs a
    /// trigram index to be fast.
    /// </summary>
    public bool IsSearched => HasTag("@search");

    /// <summary>Marked with <c>@contains</c>: has its own filter for a part of the text.</summary>
    public bool HasContains => HasTag("@contains");

    /// <summary>Only for comparing in a procedure, so nobody filters or sorts by it.</summary>
    public bool IsRowVersion => Name == "row_version";

    private bool HasTag(string tag) =>
        Comment?.Split((char[])[' ', ',', '\n', '\r', '\t']).Contains(tag, StringComparer.Ordinal) ?? false;
}

/// <summary>The prefix p_ keeps parameters apart from columns inside a procedure, and is not a part of the API.</summary>
internal sealed record ContractParameter(string Name, PgType Type, bool IsInput, bool IsOutput, bool HasDefault)
{
    public const string Prefix = "p_";

    public string JsonName { get; } =
        Naming.Camel(Name.StartsWith(Prefix, StringComparison.Ordinal) ? Name[2..] : Name);

    public bool IsRequired => IsInput && !HasDefault;
}

/// <summary>A view, a function or a procedure, which is one address of the API.</summary>
internal sealed record ContractObject(
    SqlContractModule Module,
    string Name,
    ContractKind Kind,
    IReadOnlyList<ContractColumn> Columns,
    IReadOnlyList<ContractParameter> Parameters
)
{
    public string SqlName { get; } = $"{Naming.Quote(Module.Schema)}.{Naming.Quote(Name)}";

    public string Path { get; } = $"/api/{Module.Name}/{Name.Replace('_', '-')}";

    public string OperationId { get; } = $"{Module.Name}_{Name}";

    /// <summary>With it one row has its own address.</summary>
    public ContractColumn? Id { get; } =
        Columns.FirstOrDefault(column => column is { Name: "id", Type: { IsScalar: true, Name: "uuid" } });

    public IReadOnlyList<ListFilter> Filters { get; } = Kind == ContractKind.View ? ListFilter.Of(Columns) : [];

    public IReadOnlyList<ContractColumn> Sortable { get; } =
    [
        .. Columns.Where(column =>
            column
                is {
                    IsRowVersion: false,
                    Type: { IsScalar: true, Name: not ("jsonb" or "bytea") } and not { IsText: true, Length: 0 }
                }
        ),
    ];
}
