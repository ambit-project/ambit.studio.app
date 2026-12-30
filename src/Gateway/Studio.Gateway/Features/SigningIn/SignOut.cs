using Microsoft.AspNetCore.Http.HttpResults;
using Studio.Gateway.Sessions;

namespace Studio.Gateway.Features.SigningIn;

internal static class SignOut
{
    public static void Map(IEndpointRouteBuilder auth) =>
        auth.MapPost("/sign-out", HandleAsync)
            .WithName("signOut")
            .WithSummary("Sign out")
            .WithDescription("Ends the session in all services at once and removes the cookie.");

    private static async Task<NoContent> HandleAsync(HttpContext context, SignInStore store)
    {
        // Who is signed in has a token.
        await store.EndAsync(SessionCookie.ReadTokenHash(context.Request)!);
        SessionCookie.Remove(context.Response);
        return TypedResults.NoContent();
    }
}
