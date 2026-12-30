using Microsoft.AspNetCore.Http.HttpResults;
using Studio.Shared.Sessions;

namespace Studio.Gateway.Features.Accounts;

internal static class ChangeAccount
{
    internal sealed record ChangeAccountRequest(
        long RowVersion,
        string Login,
        string Name,
        IReadOnlyList<AccountRole> Roles
    );

    public static void Map(IEndpointRouteBuilder accounts) =>
        accounts
            .MapPut("/{id:guid}", HandleAsync)
            .WithName("changeAccount")
            .WithSummary("Change the login, the name and the roles")
            .WithDescription("New roles work from the next request of the person.")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

    private static async Task<NoContent> HandleAsync(
        Guid id,
        ChangeAccountRequest request,
        CurrentUser user,
        AccountStore store,
        CancellationToken cancellationToken
    )
    {
        await store.ChangeAsync(
            user.Id,
            id,
            request.RowVersion,
            request.Login,
            request.Name,
            request.Roles,
            cancellationToken
        );
        return TypedResults.NoContent();
    }
}
