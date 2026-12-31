using Microsoft.AspNetCore.Http.HttpResults;
using Studio.Shared.Sessions;

namespace Studio.Gateway.Features.PersonalKeys;

internal static class RevokePersonalKey
{
    public static void Map(IEndpointRouteBuilder profiles) =>
        profiles
            .MapDelete("/{id:guid}/keys/{keyId:guid}", HandleAsync)
            .WithName("revokePersonalKey")
            .WithSummary("End a key of an agent for good")
            .WithDescription("The own one, or of anybody for whoever manages accounts.")
            .ProducesProblem(StatusCodes.Status409Conflict);

    private static async Task<NoContent> HandleAsync(
        Guid id,
        Guid keyId,
        CurrentUser user,
        PersonalKeyStore store,
        CancellationToken cancellationToken
    )
    {
        await store.RevokeAsync(user.Id, id, keyId, cancellationToken);
        return TypedResults.NoContent();
    }
}
