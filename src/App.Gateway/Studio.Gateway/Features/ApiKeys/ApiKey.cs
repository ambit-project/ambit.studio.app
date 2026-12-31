using Studio.Gateway.Sessions;

namespace Studio.Gateway.Features.ApiKeys;

/// <summary>The key of a program that is not a person, such as a pipeline.</summary>
internal static class ApiKey
{
    public const string Header = "X-Admin";

    public static KeyShape Shape { get; } = new("sk_");

    /// <summary>Null unless there is exactly one key, of a shape that could have been issued.</summary>
    public static byte[]? ReadHash(HttpRequest request) =>
        request.Headers[Header] is [var key] ? Shape.HashOf(key) : null;
}
