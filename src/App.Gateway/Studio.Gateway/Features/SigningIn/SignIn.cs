using System.ComponentModel;
using System.Globalization;
using Microsoft.AspNetCore.Http.HttpResults;
using Studio.Gateway.Sessions;

namespace Studio.Gateway.Features.SigningIn;

/// <summary>Opens a session. All the reasons of a refusal look the same.</summary>
internal static class SignIn
{
    private sealed record SignInRequest(string Login, string Password)
    {
        // A record prints its fields, and a password must not get to a log.
        public override string ToString() => nameof(SignInRequest);
    }

    public static void Map(IEndpointRouteBuilder auth) =>
        auth.MapPost("/sign-in", HandleAsync)
            .AllowAnonymous()
            .WithName("signIn")
            .WithSummary("Sign in")
            .WithDescription("Sets the session cookie.")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

    private static async Task<Results<NoContent, ProblemHttpResult>> HandleAsync(
        [Description("Login and password")] SignInRequest request,
        HttpContext context,
        SignInStore store,
        Passwords passwords,
        SignInLimit limit,
        CancellationToken cancellationToken
    )
    {
        var address = context.Connection.RemoteIpAddress;
        // First, so a refused attempt costs neither a query nor a comparison.
        if (limit.IsReached(address))
        {
            context.Response.Headers.RetryAfter = SignInLimit.Step.TotalSeconds.ToString(CultureInfo.InvariantCulture);
            return TypedResults.Problem(
                statusCode: StatusCodes.Status429TooManyRequests,
                detail: "Too many failed attempts from your network. Try again in a few minutes."
            );
        }

        var origin = BrowserOrigin.Of(context);
        var login = request.Login.Trim();
        var candidate = await store.FindAsync(login, cancellationToken);
        // Compared also without a candidate, so the time of the answer does not tell whether the account exists. No
        // connection to the database is held here.
        if (!passwords.Matches(request.Password, candidate?.PasswordHash))
        {
            limit.Failed(address);
            await store.FailedAsync(login, origin);
            return Refused();
        }

        var token = SessionToken.New();
        if (!await store.OpenAsync(candidate!, SessionToken.Hash(token), origin, cancellationToken))
        {
            return Refused();
        }
        SessionCookie.Write(context.Response, token);
        return TypedResults.NoContent();
    }

    private static ProblemHttpResult Refused() =>
        TypedResults.Problem(
            statusCode: StatusCodes.Status401Unauthorized,
            detail: "Wrong login or password. After five wrong passwords signing in pauses for 15 minutes."
        );
}
