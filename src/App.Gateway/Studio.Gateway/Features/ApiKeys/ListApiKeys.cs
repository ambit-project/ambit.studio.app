using Microsoft.AspNetCore.Http.HttpResults;
using Studio.Shared.Sessions;

namespace Studio.Gateway.Features.ApiKeys;

internal static class ListApiKeys
{
    public static void Map(IEndpointRouteBuilder keys) =>
        keys.MapGet("", HandleAsync).WithName("listApiKeys").WithSummary("List all keys, the newest first");

    private static async Task<Ok<IReadOnlyList<ApiKeyResponse>>> HandleAsync(
        CurrentUser user,
        ApiKeyStore store,
        CancellationToken cancellationToken
    ) => TypedResults.Ok(await store.ListAsync(user.Id, cancellationToken));
}
