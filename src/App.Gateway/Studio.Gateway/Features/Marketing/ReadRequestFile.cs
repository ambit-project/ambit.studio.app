using App.Files;
using Microsoft.AspNetCore.Http.HttpResults;
using Studio.Shared.Sessions;

namespace Studio.Gateway.Features.Marketing;

/// <summary>Always to be saved and never opened as a page. An img element on our page shows a picture anyway.</summary>
internal static class ReadRequestFile
{
    public static void Map(IEndpointRouteBuilder files) =>
        files
            .MapGet("/{id:guid}", HandleAsync)
            .WithName("readRequestFile")
            .WithSummary("Get a file of a request")
            .Produces<byte[]>(
                contentType: FileKind.Pdf,
                additionalContentTypes: [PictureHeader.Png, PictureHeader.Jpeg]
            );

    private static async Task<Results<FileStreamHttpResult, NotFound, ProblemHttpResult>> HandleAsync(
        Guid requestId,
        Guid id,
        CurrentUser user,
        HttpResponse response,
        RequestFileStore store,
        FilePlaces places,
        CancellationToken cancellationToken
    )
    {
        var place = places.TakeDownload(user.Id);
        // The file is sent after this method, so the place is free only when the whole answer is over.
        response.RegisterForDispose(place);
        if (!place.IsAcquired)
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status429TooManyRequests,
                detail: "Too many files at once. Wait until the others are saved."
            );
        }
        if (
            await store.FindAsync(user.Id, requestId, id, cancellationToken) is not { } file
            || await store.OpenAsync(file, cancellationToken) is not { } content
        )
        {
            return TypedResults.NotFound();
        }
        // So that a download cut in half is not taken for the whole file.
        response.ContentLength = file.Size;
        return TypedResults.Stream(content, file.ContentType, file.Name);
    }
}
