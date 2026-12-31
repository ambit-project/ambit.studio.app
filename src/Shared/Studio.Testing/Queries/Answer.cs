namespace Studio.Testing.Queries;

/// <summary>What a procedure gave back, by the names from the database without p_.</summary>
public sealed class Answer(IDictionary<string, object?> row)
{
    /// <summary>A null is an answer only for a type of a value with a question mark, e.g. long?.</summary>
    public T Get<T>(string name) =>
        !row.TryGetValue($"p_{name}", out var given)
            ? throw new InvalidOperationException($"There is no p_{name}, only: {string.Join(", ", row.Keys)}.")
            : given switch
            {
                T value => value,
                null when Nullable.GetUnderlyingType(typeof(T)) is not null => default!,
                _ => throw new InvalidOperationException(
                    $"p_{name} is {given?.GetType().Name ?? "null"}, not {typeof(T).Name}."
                ),
            };
}
