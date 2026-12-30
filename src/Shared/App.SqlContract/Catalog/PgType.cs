using App.SqlContract.Values;

namespace App.SqlContract.Catalog;

/// <summary>
/// A type of PostgreSQL. A domain is already its base type. The length is known only for columns, because PostgreSQL does not
/// keep it for parameters.
/// </summary>
internal sealed record PgType(string Name, int Length = 0, PgType? Element = null, CompositeType? Composite = null)
{
    public bool IsScalar => Element is null && Composite is null;

    public bool IsText => IsScalar && Name is "text" or "varchar" or "bpchar";

    /// <summary>Objects are only taken in, because views and functions have columns instead.</summary>
    public bool IsSupported(bool isInput) =>
        this switch
        {
            { Element: { } element } => element is { Element: null, Name: not "jsonb" } && element.IsSupported(isInput),
            { Composite: { } composite } => isInput
                && composite.Attributes.Count > 0
                && composite.Attributes.All(attribute =>
                    attribute.Type.IsScalar && attribute.Type.IsSupported(isInput)
                ),
            _ => Scalar.Find(Name) is not null,
        };
}

internal sealed record CompositeType(string SqlName, IReadOnlyList<ContractColumn> Attributes);
