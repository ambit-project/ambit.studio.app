using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Studio.Shared.Sessions;

public sealed class SessionOptions : AuthenticationSchemeOptions
{
    /// <summary>The gateway finds the hash through the cookie, a service in the header from the gateway.</summary>
    public Func<HttpRequest, byte[]?> ReadTokenHash { get; set; } = _ => null;

    public bool Prolong { get; set; }
}

internal sealed class SessionAuthenticationHandler(
    IOptionsMonitor<SessionOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder,
    SessionStore sessions
) : AuthenticationHandler<SessionOptions>(options, logger, encoder)
{
    public const string SchemeName = "session";

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (
            Options.ReadTokenHash(Request) is not { } tokenHash
            || await sessions.FindAsync(tokenHash, Options.Prolong, Context.RequestAborted) is not { } user
        )
        {
            return AuthenticateResult.NoResult();
        }
        return AuthenticateResult.Success(new(user.ToPrincipal(SchemeName), SchemeName));
    }

    protected override Task HandleChallengeAsync(AuthenticationProperties properties) =>
        RefuseAsync(StatusCodes.Status401Unauthorized, "Sign in first.");

    protected override Task HandleForbiddenAsync(AuthenticationProperties properties) =>
        RefuseAsync(StatusCodes.Status403Forbidden, "You are not allowed to do this.");

    private Task RefuseAsync(int status, string detail) =>
        TypedResults.Problem(statusCode: status, detail: detail).ExecuteAsync(Context);
}
