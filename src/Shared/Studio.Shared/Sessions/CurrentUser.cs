using System.Reflection;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;

namespace Studio.Shared.Sessions;

/// <summary>The signed-in person. An endpoint takes it as a parameter. The only place that knows the claims.</summary>
public sealed record CurrentUser(
    Guid Id,
    string Login,
    string Name,
    bool MustChangePassword,
    IReadOnlyList<string> Permissions
) : IBindableFromHttpContext<CurrentUser>
{
    private const string Permission = "permission";
    private const string TemporaryPassword = "temporary_password";
    private const string Agent = "agent";
    private const string ReadOnly = "read_only";

    /// <summary>An agent that works on behalf of the person, with their key.</summary>
    public bool IsAgent { get; init; }

    /// <summary>The key of the agent does not let it change anything.</summary>
    public bool IsReadOnly { get; init; }

    public static ValueTask<CurrentUser?> BindAsync(HttpContext context, ParameterInfo parameter) =>
        ValueTask.FromResult<CurrentUser?>(Of(context.User));

    private static CurrentUser Of(ClaimsPrincipal principal) =>
        new(
            Guid.Parse(principal.FindFirstValue(ClaimTypes.NameIdentifier)!),
            principal.FindFirstValue(ClaimTypes.Upn)!,
            principal.FindFirstValue(ClaimTypes.Name)!,
            principal.HasClaim(claim => claim.Type == TemporaryPassword),
            [.. principal.FindAll(Permission).Select(claim => claim.Value)]
        )
        {
            IsAgent = IsByAgent(principal),
            IsReadOnly = MayOnlyRead(principal),
        };

    internal static bool Can(ClaimsPrincipal principal, string permission) =>
        principal.HasClaim(Permission, permission);

    internal static bool IsByAgent(ClaimsPrincipal principal) => principal.HasClaim(claim => claim.Type == Agent);

    internal static bool MayOnlyRead(ClaimsPrincipal principal) => principal.HasClaim(claim => claim.Type == ReadOnly);

    internal ClaimsPrincipal ToPrincipal(string scheme)
    {
        var identity = new ClaimsIdentity(scheme);
        identity.AddClaim(new Claim(ClaimTypes.NameIdentifier, Id.ToString()));
        identity.AddClaim(new Claim(ClaimTypes.Upn, Login));
        identity.AddClaim(new Claim(ClaimTypes.Name, Name));
        identity.AddClaims(Permissions.Select(permission => new Claim(Permission, permission)));
        if (MustChangePassword)
        {
            identity.AddClaim(new Claim(TemporaryPassword, ""));
        }
        if (IsAgent)
        {
            identity.AddClaim(new Claim(Agent, ""));
        }
        if (IsReadOnly)
        {
            identity.AddClaim(new Claim(ReadOnly, ""));
        }
        return new ClaimsPrincipal(identity);
    }
}
