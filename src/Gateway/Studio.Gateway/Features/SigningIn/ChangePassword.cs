using Microsoft.AspNetCore.Http.HttpResults;
using Studio.Gateway.Sessions;
using Studio.Shared.Sessions;

namespace Studio.Gateway.Features.SigningIn;

/// <summary>The person changes their own password, also a temporary one.</summary>
internal static class ChangePassword
{
    private sealed record ChangePasswordRequest(string CurrentPassword, string NewPassword)
    {
        // A record prints its fields, and a password must not get to a log.
        public override string ToString() => nameof(ChangePasswordRequest);
    }

    public static void Map(IEndpointRouteBuilder auth) =>
        auth.MapPut("/password", HandleAsync)
            .WithName("changePassword")
            .WithSummary("Change the own password")
            .WithDescription("Ends the other sessions of the person. This one stays.");

    private static async Task<Results<NoContent, ValidationProblem>> HandleAsync(
        ChangePasswordRequest request,
        HttpContext context,
        CurrentUser user,
        SignInStore store,
        Passwords passwords,
        CancellationToken cancellationToken
    )
    {
        if (Passwords.Check(request.NewPassword) is { } wrong)
        {
            return Refused("newPassword", wrong);
        }
        if (request.NewPassword == request.CurrentPassword)
        {
            return Refused("newPassword", "Choose a password different from the current one.");
        }

        // The same way as signing in, with the same pause: a stolen session must not be a way to guess the password.
        var candidate = await store.FindAsync(user.Login, cancellationToken);
        if (!passwords.Matches(request.CurrentPassword, candidate?.PasswordHash))
        {
            await store.FailedAsync(user.Login, context.Connection.RemoteIpAddress);
            return WrongCurrent();
        }
        var changed = await store.ChangeOwnPasswordAsync(
            user.Id,
            candidate!.PasswordHash,
            passwords.Hash(request.NewPassword),
            SessionCookie.ReadTokenHash(context.Request)!,
            cancellationToken
        );
        return changed ? TypedResults.NoContent() : WrongCurrent();
    }

    private static ValidationProblem WrongCurrent() =>
        Refused("currentPassword", "Wrong password. After five wrong ones there is a pause of 15 minutes.");

    private static ValidationProblem Refused(string field, string reason) =>
        TypedResults.ValidationProblem(new Dictionary<string, string[]> { [field] = [reason] }, detail: reason);
}
