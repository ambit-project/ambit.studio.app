using Microsoft.AspNetCore.Http.HttpResults;
using Studio.Gateway.Features.SigningIn;
using Studio.Shared.Sessions;

namespace Studio.Gateway.Features.Accounts;

internal static class CreateAccount
{
    private sealed record CreateAccountRequest(string Login, string Name, IReadOnlyList<AccountRole> Roles);

    public static void Map(IEndpointRouteBuilder accounts) =>
        accounts
            .MapPost("", HandleAsync)
            .WithName("createAccount")
            .WithSummary("Create an account")
            .WithDescription("Returns a temporary password, which cannot be read again.")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status409Conflict);

    private static async Task<Ok<TemporaryPasswordResponse>> HandleAsync(
        CreateAccountRequest request,
        CurrentUser user,
        AccountStore store,
        Passwords passwords,
        CancellationToken cancellationToken
    )
    {
        var password = Passwords.NewTemporary();
        var id = await store.CreateAsync(
            user.Id,
            request.Login,
            request.Name,
            request.Roles,
            passwords.Hash(password),
            cancellationToken
        );
        return TypedResults.Ok(new TemporaryPasswordResponse(id, password));
    }
}
