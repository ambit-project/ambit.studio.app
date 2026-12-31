namespace Studio.Gateway.Sessions;

/// <summary>
/// What a key looks like that a program shows instead of a session. As hard to guess as the token of a session, and made the
/// same way.
/// </summary>
/// <param name="prefix">So that a key left in a file or a log is easy to find, also for the scanners of repositories.</param>
internal sealed class KeyShape(string prefix)
{
    private const int Shown = 4;

    public string New() => prefix + SessionToken.New();

    /// <summary>What a person recognizes the key by.</summary>
    public string BeginningOf(string key) => key[..(prefix.Length + Shown)];

    /// <summary>Null for a shape that could not have been issued. Such are never looked up.</summary>
    public byte[]? HashOf(string? key) =>
        key is not null
        && key.StartsWith(prefix, StringComparison.Ordinal)
        && SessionToken.IsWellFormed(key[prefix.Length..])
            ? SessionToken.Hash(key)
            : null;
}
