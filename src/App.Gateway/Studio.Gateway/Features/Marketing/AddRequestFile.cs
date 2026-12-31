using System.ComponentModel;
using App.Files;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Studio.Shared.Sessions;

namespace Studio.Gateway.Features.Marketing;

/// <summary>
/// The body is the file itself, so there is no form and nothing to take apart. A page of somebody else cannot send it, because
/// changes come only from our own pages.
/// </summary>
internal static class AddRequestFile
{
    private const int MaxBytes = 10 * 1024 * 1024;
    private const string TooBig = "This file has more than 10 MB.";
    private const string WrongKind = "This is not a PNG, a JPEG or a PDF.";

    private sealed record AddedFileResponse(Guid Id);

    public static void Map(IEndpointRouteBuilder files) =>
        files
            .MapPost("", HandleAsync)
            .WithName("addRequestFile")
            .WithSummary("Add a file to a request")
            .WithDescription("PNG, JPEG or PDF of at most 10 MB, for the person who works on the request.")
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status413PayloadTooLarge)
            // One byte more, so that a file which is too big gets our answer and not a broken connection.
            .WithMetadata(new RequestSizeLimitAttribute(MaxBytes + 1));

    private static async Task<Results<Ok<AddedFileResponse>, ValidationProblem, ProblemHttpResult>> HandleAsync(
        Guid requestId,
        [Description("The name of the file")] string name,
        Stream body,
        HttpRequest http,
        CurrentUser user,
        RequestFileStore store,
        FilePlaces places,
        CancellationToken cancellationToken
    )
    {
        using var place = places.TakeUpload(user.Id);
        if (!place.IsAcquired)
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status429TooManyRequests,
                detail: "Too many files at once. Wait until the others are sent."
            );
        }
        await store.CheckAsync(user.Id, requestId, cancellationToken);
        if (await ReadAsync(body, http.ContentLength, cancellationToken) is not { } content)
        {
            return TypedResults.Problem(statusCode: StatusCodes.Status413PayloadTooLarge, detail: TooBig);
        }
        if (FileKind.Read(content) is not { } type)
        {
            return TypedResults.ValidationProblem(
                new Dictionary<string, string[]> { ["file"] = [WrongKind] },
                detail: WrongKind
            );
        }
        // Not stopped any more when the client goes away, because then the file could stay without its row.
        var id = await store.AddAsync(user.Id, requestId, name, new StoredFile(content, type), CancellationToken.None);
        return TypedResults.Ok(new AddedFileResponse(id));
    }

    /// <summary>Null when it is too big. Stops there, also when the client did not say how much it sends.</summary>
    private static async Task<byte[]?> ReadAsync(Stream body, long? length, CancellationToken cancellationToken)
    {
        if (length > MaxBytes)
        {
            return null;
        }
        using var content = new MemoryStream();
        var part = new byte[64 * 1024];
        while (await body.ReadAsync(part, cancellationToken) is > 0 and var read)
        {
            if (content.Length + read > MaxBytes)
            {
                return null;
            }
            content.Write(part, 0, read);
        }
        return content.ToArray();
    }
}
