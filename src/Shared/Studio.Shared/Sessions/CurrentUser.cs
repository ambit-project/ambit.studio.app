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

    public static ValueTask<CurrentUser?> BindAsync(HttpContext context, ParameterInfo parameter) =>
        ValueTask.FromResult<CurrentUser?>(Of(context.User));

    private static CurrentUser Of(ClaimsPrincipal principal) =>
        new(
            Guid.Parse(principal.FindFirstValue(ClaimTypes.NameIdentifier)!),
            principal.FindFirstValue(ClaimTypes.Upn)!,
            principal.FindFirstValue(ClaimTypes.Name)!,
            principal.HasClaim(claim => claim.Type == TemporaryPassword),
            [.. principal.FindAll(Permission).Select(claim => claim.Value)]
        );

    internal static bool Can(ClaimsPrincipal principal, string permission) =>
        principal.HasClaim(Permission, permission);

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
        return new ClaimsPrincipal(identity);
    }
}
