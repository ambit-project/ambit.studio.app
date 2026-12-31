using Studio.Gateway.Sessions;

namespace Studio.Gateway.Features.ApiKeys;

/// <summary>What a program shows instead of a session. As hard to guess as the token of a session, and made the same way.</summary>
internal static class ApiKey
{
    public const string Header = "X-Admin";

    /// <summary>So that a key left in a file or a log is easy to find, also for the scanners of repositories.</summary>
    private const string Prefix = "sk_";

    private const int Shown = 4;

    public static string New() => Prefix + SessionToken.New();

    /// <summary>What a person recognizes the key by.</summary>
    public static string BeginningOf(string key) => key[..(Prefix.Length + Shown)];

    /// <summary>Null unless there is exactly one key, of a shape that could have been issued. Such are never looked up.</summary>
    public static byte[]? ReadHash(HttpRequest request) =>
        request.Headers[Header] is [{ } key]
        && key.StartsWith(Prefix, StringComparison.Ordinal)
        && SessionToken.IsWellFormed(key[Prefix.Length..])
            ? SessionToken.Hash(key)
            : null;
}
