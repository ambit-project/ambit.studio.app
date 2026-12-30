using System.ComponentModel;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Net.Http.Headers;

namespace Studio.Gateway.Features.Profiles;

internal static class ReadAvatar
{
    public static void Map(IEndpointRouteBuilder routes) =>
        routes
            .MapGet("/api/avatars/{key:guid}", HandleAsync)
            .WithTags("Profiles")
            .RequireAuthorization()
            .WithName("readAvatar")
            .WithSummary("Get a picture")
            .WithDescription("For every signed-in person, because pictures are shown next to names.")
            .Produces<byte[]>(contentType: AvatarPicture.ContentType)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

    private static async Task<Results<FileContentHttpResult, NotFound>> HandleAsync(
        [Description("From the profile, the account or the signed-in person")] Guid key,
        HttpResponse response,
        AvatarFiles files,
        CancellationToken cancellationToken
    )
    {
        if (await files.FindAsync(key, cancellationToken) is not { } picture)
        {
            return TypedResults.NotFound();
        }
        // A new picture has a new key, so this one never changes. Only the browser of the person may keep it.
        response.Headers[HeaderNames.CacheControl] = "private, max-age=31536000, immutable";
        return TypedResults.File(picture.Content, AvatarPicture.ContentType);
    }
}
