using Microsoft.AspNetCore.Http.HttpResults;
using Studio.Shared.Sessions;

namespace Studio.Gateway.Features.ApiKeys;

internal static class RevokeApiKey
{
    public static void Map(IEndpointRouteBuilder keys) =>
        keys.MapPost("/{id:guid}/revoke", HandleAsync)
            .WithName("revokeApiKey")
            .WithSummary("End a key for good")
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

    private static async Task<NoContent> HandleAsync(
        Guid id,
        CurrentUser user,
        ApiKeyStore store,
        CancellationToken cancellationToken
    )
    {
        await store.RevokeAsync(user.Id, id, cancellationToken);
        return TypedResults.NoContent();
    }
}
