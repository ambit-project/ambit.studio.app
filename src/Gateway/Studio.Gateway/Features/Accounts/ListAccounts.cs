using Microsoft.AspNetCore.Http.HttpResults;
using Studio.Shared.Sessions;

namespace Studio.Gateway.Features.Accounts;

internal static class ListAccounts
{
    public static void Map(IEndpointRouteBuilder accounts) =>
        accounts.MapGet("", HandleAsync).WithName("listAccounts").WithSummary("List all accounts by name");

    private static async Task<Ok<IReadOnlyList<AccountResponse>>> HandleAsync(
        CurrentUser user,
        AccountStore store,
        CancellationToken cancellationToken
    ) => TypedResults.Ok(await store.ListAsync(user.Id, cancellationToken));
}
