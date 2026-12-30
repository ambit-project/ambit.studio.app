using Microsoft.AspNetCore.Http.HttpResults;
using Studio.Gateway.Features.SigningIn;
using Studio.Shared.Sessions;

namespace Studio.Gateway.Features.Accounts;

internal static class GiveTemporaryPassword
{
    public static void Map(IEndpointRouteBuilder accounts) =>
        accounts
            .MapPost("/{id:guid}/temporary-password", HandleAsync)
            .WithName("giveTemporaryPassword")
            .WithSummary("Give a new temporary password")
            .WithDescription("Ends the sessions of the person. The password cannot be read again.")
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

    private static async Task<Ok<TemporaryPasswordResponse>> HandleAsync(
        Guid id,
        AccountVersionRequest request,
        CurrentUser user,
        AccountStore store,
        Passwords passwords,
        CancellationToken cancellationToken
    )
    {
        var password = Passwords.NewTemporary();
        await store.SetTemporaryPasswordAsync(
            user.Id,
            id,
            request.RowVersion,
            passwords.Hash(password),
            cancellationToken
        );
        return TypedResults.Ok(new TemporaryPasswordResponse(id, password));
    }
}
