using System.ComponentModel;

namespace Studio.Gateway.Features.Accounts;

internal sealed record AccountResponse(
    Guid Id,
    string Login,
    string Name,
    IReadOnlyList<AccountRole> Roles,
    [property: Description("False when blocked")] bool IsActive,
    [property: Description("The password was given by an administrator and has not been changed yet")]
        bool MustChangePassword,
    [property: Description("Null when the person has never signed in")] DateTime? LastSignInAt,
    [property: Description("Send it back with a change. Compare only for equality, it does not count anything")]
        long RowVersion,
    [property: Description("Key of the picture, or null without one")] Guid? Avatar
);

/// <summary>Which version of the account the person was looking at.</summary>
internal sealed record AccountVersionRequest([property: Description("The rowVersion that was read")] long RowVersion);

internal sealed record TemporaryPasswordResponse(
    Guid Id,
    [property: Description("Shown only now. The person has to change it at the first sign-in")] string TemporaryPassword
)
{
    // A record prints its fields, and a password must not get to a log.
    public override string ToString() => nameof(TemporaryPasswordResponse);
}
