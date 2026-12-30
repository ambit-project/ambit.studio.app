using System.ComponentModel;
using Studio.Gateway.Features.Accounts;

namespace Studio.Gateway.Features.Profiles;

internal sealed record ProfileResponse(
    Guid Id,
    string Login,
    string Name,
    IReadOnlyList<AccountRole> Roles,
    [property: Description("What the roles allow")] IReadOnlyList<string> Permissions,
    [property: Description("False when blocked")] bool IsActive,
    DateTime CreatedAt,
    [property: Description("Key of the picture, or null without one")] Guid? Avatar,
    [property: Description("Where the person is signed in now. The session that asks comes first")]
        IReadOnlyList<SessionResponse> Sessions,
    [property: Description("The last 10 attempts of the last 30 days, the newest first")]
        IReadOnlyList<SignInResponse> SignIns
);

internal sealed record SessionResponse(
    Guid Id,
    [property: Description("Null when it is not known")] string? Address,
    [property: Description("What the browser says about itself")] string? Browser,
    DateTime CreatedAt,
    [property: Description("To the nearest minute")] DateTime LastUsedAt,
    [property: Description("The session that asks")] bool IsCurrent
);

internal sealed record SignInResponse(
    long Id,
    [property: Description("Null when it is not known")] string? Address,
    [property: Description("What the browser says about itself")] string? Browser,
    [property: Description("False for a wrong password")] bool Succeeded,
    DateTime AttemptedAt
);
