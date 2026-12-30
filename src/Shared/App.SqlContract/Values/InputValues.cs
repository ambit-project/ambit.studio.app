using System.Text.Json;
using App.SqlContract.Catalog;
using App.SqlContract.Problems;

namespace App.SqlContract.Values;

/// <summary>Reads values of a request. A wrong one is refused with the name of its field.</summary>
internal static class InputValues
{
    extension(PgType type)
    {
        public object Parse(string text, string field) =>
            type.Element is null
                ? Checked(type, field, scalar => scalar.Parse(text))
                : throw new InvalidRequestException(field, "A list cannot be sent in the address.");

        public object? Read(JsonElement json, string field) =>
            type switch
            {
                _ when json.ValueKind == JsonValueKind.Null => null,
                { Element.Composite: { } item } => CompositeText.WriteArray(json, item, field),
                { Element: { } element } => ReadArray(element, json, field),
                { Composite: { } composite } => CompositeText.Write(json, composite, field),
                _ => Checked(type, field, scalar => scalar.Read(json)),
            };

        /// <summary>An array may have empty places, so its type in C# has to allow them.</summary>
        public Array ToArray(IReadOnlyList<object?> values)
        {
            var clrType = Scalar.Of(type.Name).ClrType;
            var array = Array.CreateInstance(
                clrType.IsValueType ? typeof(Nullable<>).MakeGenericType(clrType) : clrType,
                values.Count
            );
            for (var i = 0; i < values.Count; i++)
            {
                array.SetValue(values[i], i);
            }
            return array;
        }
    }

    private static Array ReadArray(PgType element, JsonElement json, string field)
    {
        if (json.ValueKind != JsonValueKind.Array)
        {
            throw new InvalidRequestException(field, "Expected a list.");
        }
        return element.ToArray([.. json.EnumerateArray().Select((item, i) => element.Read(item, $"{field}[{i}]"))]);
    }

    private static object Checked(PgType type, string field, Func<Scalar, object> read)
    {
        var scalar = Scalar.Of(type.Name);
        object value;
        try
        {
            value = read(scalar);
        }
        catch (Exception error) when (error is FormatException or InvalidOperationException or OverflowException)
        {
            throw new InvalidRequestException(field, $"Expected {scalar.Expected}.");
        }
        return type.Length > 0 && value is string text && text.Length > type.Length
            ? throw new InvalidRequestException(field, $"At most {type.Length} characters.")
            : value;
    }
}
