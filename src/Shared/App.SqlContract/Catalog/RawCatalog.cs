namespace App.SqlContract.Catalog;

/// <summary>The rows of the catalog as they are, before anybody asks whether they make a contract.</summary>
internal sealed record RawCatalog(
    IReadOnlySet<string> Schemas,
    IReadOnlyList<RawObject> Objects,
    ILookup<long, RawColumn> Columns,
    IReadOnlyDictionary<long, RawSignature> Signatures,
    IReadOnlyDictionary<long, RawType> Types,
    IReadOnlySet<(long Table, int Column)> NotNullColumns
);

/// <param name="Kind">v is a view, f a function and p a procedure.</param>
/// <param name="ViewTree">The query of a view, as PostgreSQL keeps it.</param>
internal sealed record RawObject(
    long Id,
    string Schema,
    string Name,
    char Kind,
    string Owner,
    bool OwnerSkipsRowSecurity,
    bool IsUsable,
    bool IsVolatile,
    bool ReturnsTable,
    string? ViewTree,
    string? Comment
);

internal sealed record RawColumn(string Name, long Type, int Modifier, string? Comment);

/// <param name="Modes">i, o, b for in and out, v for variadic, and t for a column of the returned table.</param>
/// <param name="Defaults">How many of the last inputs have a default value.</param>
internal sealed record RawSignature(long[] Types, char[]? Modes, string[]? Names, int Defaults);

/// <param name="Kind">d is a domain, c a composite type.</param>
internal sealed record RawType(
    long Id,
    string Schema,
    string Name,
    char Kind,
    bool IsArray,
    long Element,
    long Base,
    int Modifier,
    long Relation
);
