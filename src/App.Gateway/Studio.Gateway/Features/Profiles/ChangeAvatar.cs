using System.ComponentModel;
using Microsoft.AspNetCore.Http.HttpResults;
using Studio.Shared.Sessions;

namespace Studio.Gateway.Features.Profiles;

/// <summary>Only the own picture. Of two changes at once the later one stays.</summary>
internal static class ChangeAvatar
{
    private sealed record ChangeAvatarRequest(
        [property: Description("JPEG of 256 × 256 pixels, at most 100 kB, in Base64")] byte[] Content
    );

    public static void Map(IEndpointRouteBuilder profiles) =>
        profiles
            .MapPut("/own/avatar", HandleAsync)
            .WithName("changeAvatar")
            .WithSummary("Change the own picture")
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

    private static async Task<Results<NoContent, ValidationProblem>> HandleAsync(
        ChangeAvatarRequest request,
        CurrentUser user,
        ProfileStore store,
        AvatarFiles files,
        CancellationToken cancellationToken
    )
    {
        if (!AvatarPicture.IsGood(request.Content))
        {
            const string reason = "This is not a JPEG of 256 × 256 pixels with at most 100 kB.";
            return TypedResults.ValidationProblem(
                new Dictionary<string, string[]> { ["content"] = [reason] },
                detail: reason
            );
        }
        // The file first, so that a row never points at nothing.
        var key = await files.SaveAsync(request.Content, cancellationToken);
        await files.ForgetAsync(await store.SetAvatarAsync(user.Id, key, cancellationToken));
        return TypedResults.NoContent();
    }
}
