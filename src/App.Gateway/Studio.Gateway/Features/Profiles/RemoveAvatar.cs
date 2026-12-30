using Microsoft.AspNetCore.Http.HttpResults;
using Studio.Shared.Sessions;

namespace Studio.Gateway.Features.Profiles;

internal static class RemoveAvatar
{
    public static void Map(IEndpointRouteBuilder profiles) =>
        profiles
            .MapDelete("/{id:guid}/avatar", HandleAsync)
            .WithName("removeAvatar")
            .WithSummary("Remove a picture")
            .WithDescription("The own one, or of anybody for whoever manages accounts.");

    private static async Task<NoContent> HandleAsync(
        Guid id,
        CurrentUser user,
        ProfileStore store,
        AvatarFiles files,
        CancellationToken cancellationToken
    )
    {
        await files.ForgetAsync(await store.RemoveAvatarAsync(user.Id, id, cancellationToken));
        return TypedResults.NoContent();
    }
}
