using System.Text.Json.Serialization;

namespace Studio.Gateway.Features.ApiKeys;

[JsonConverter(typeof(JsonStringEnumConverter<ApiKeyState>))]
internal enum ApiKeyState
{
    [JsonStringEnumMemberName("active")]
    Active,

    [JsonStringEnumMemberName("expired")]
    Expired,

    [JsonStringEnumMemberName("revoked")]
    Revoked,

    /// <summary>The person who made it is blocked, or may not have keys any more.</summary>
    [JsonStringEnumMemberName("blocked")]
    Blocked,
}

/// <param name="Beginning">The key itself cannot be read again.</param>
internal sealed record ApiKeyResponse(
    Guid Id,
    string Name,
    string Beginning,
    Guid CreatedBy,
    string CreatedByName,
    DateTime CreatedAt,
    DateTime ValidUntil,
    DateTime? LastUsedAt,
    ApiKeyState State
);

/// <summary>The only moment when the key can be read.</summary>
internal sealed record NewApiKeyResponse(Guid Id, string Key)
{
    // A record prints its fields, and a key must not get to a log.
    public override string ToString() => nameof(NewApiKeyResponse);
}
