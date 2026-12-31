using Studio.Gateway.Sessions;

namespace Studio.Gateway.Features.PersonalKeys;

/// <summary>The key of an agent that works on behalf of a person. It opens only the address for agents.</summary>
internal static class PersonalKey
{
    private const string Scheme = "Bearer ";

    public static KeyShape Shape { get; } = new("pat_");

    /// <summary>
    /// Null unless there is exactly one key, of a shape that could have been issued. Clients of agents can send this header, and a
    /// foreign page cannot make a browser send it.
    /// </summary>
    public static byte[]? ReadHash(HttpRequest request) =>
        request.Headers.Authorization is [{ } text] && text.StartsWith(Scheme, StringComparison.OrdinalIgnoreCase)
            ? Shape.HashOf(text[Scheme.Length..].Trim())
            : null;
}
