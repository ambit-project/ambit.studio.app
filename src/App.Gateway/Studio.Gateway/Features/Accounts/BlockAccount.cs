using Microsoft.AspNetCore.Http.HttpResults;
using Studio.Shared.Sessions;

namespace Studio.Gateway.Features.Accounts;

internal static class BlockAccount
{
    public static void Map(IEndpointRouteBuilder accounts) =>
        accounts
            .MapPost("/{id:guid}/block", HandleAsync)
            .WithName("blockAccount")
            .WithSummary("Block a person and end their sessions")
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
        await store.SetActiveAsync(user.Id, id, request.RowVersion, isActive: false, cancellationToken);
        return TypedResults.NoContent();
    }
}
