using Microsoft.AspNetCore.Http.HttpResults;
using Studio.Gateway.Sessions;
using Studio.Shared.Sessions;

namespace Studio.Gateway.Features.Profiles;

internal static class ShowProfile
{
    public static void Map(IEndpointRouteBuilder profiles) =>
        profiles
            .MapGet("/{id:guid}", HandleAsync)
            .WithName("showProfile")
            .WithSummary("Get a person with their sessions and last sign-ins")
            .WithDescription("Everybody sees their own profile. Whoever manages accounts sees all of them.");

    private static async Task<Ok<ProfileResponse>> HandleAsync(
        Guid id,
        HttpRequest request,
        CurrentUser user,
        ProfileStore store,
        CancellationToken cancellationToken
    ) => TypedResults.Ok(await store.FindAsync(user.Id, id, SessionCookie.ReadTokenHash(request)!, cancellationToken));
}
