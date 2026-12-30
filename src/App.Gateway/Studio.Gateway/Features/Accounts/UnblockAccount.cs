using Microsoft.AspNetCore.Http.HttpResults;
using Studio.Shared.Sessions;

namespace Studio.Gateway.Features.Accounts;

internal static class UnblockAccount
{
    public static void Map(IEndpointRouteBuilder accounts) =>
        accounts
            .MapPost("/{id:guid}/unblock", HandleAsync)
            .WithName("unblockAccount")
            .WithSummary("Let a blocked person sign in again")
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

    private static async Task<NoContent> HandleAsync(
        Guid id,
        AccountVersionRequest request,
        CurrentUser user,
        AccountStore store,
        CancellationToken cancellationToken
    )
    {
        await store.SetActiveAsync(user.Id, id, request.RowVersion, isActive: true, cancellationToken);
        return TypedResults.NoContent();
    }
}
