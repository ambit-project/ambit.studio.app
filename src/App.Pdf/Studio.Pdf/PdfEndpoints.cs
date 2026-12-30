using System.Text;

namespace Studio.Pdf;

internal static class PdfEndpoints
{
    private const string Sample = "<!doctype html><html lang=\"en\"><title>Sample</title><p>Sample</p></html>";

    private sealed record Refusal(IReadOnlyList<string> Codes);

    public static void Map(WebApplication app)
    {
        app.MapPost("/pdf", DrawAsync);
        app.MapGet("/health/ready", CheckAsync);
    }

    /// <summary>The body is the document. Pictures are inside it, because nothing else is read.</summary>
    private static async Task<IResult> DrawAsync(
        HttpRequest request,
        DateTimeOffset created,
        Fagus fagus,
        CancellationToken cancellationToken
    ) =>
        await fagus.DrawAsync(request.Body, created, cancellationToken) switch
        {
            { Pdf: { } pdf } => TypedResults.Bytes(pdf, "application/pdf"),
            { IsTooSlow: true } => TypedResults.StatusCode(StatusCodes.Status503ServiceUnavailable),
            { Codes: var codes } => TypedResults.UnprocessableEntity(new Refusal(codes)),
        };

    /// <summary>Draws, because the program could be missing while the service listens.</summary>
    private static async Task<IResult> CheckAsync(Fagus fagus, CancellationToken cancellationToken)
    {
        using var sample = new MemoryStream(Encoding.UTF8.GetBytes(Sample));
        var drawing = await fagus.DrawAsync(sample, DateTimeOffset.UnixEpoch, cancellationToken);
        return drawing.Pdf is null
            ? TypedResults.StatusCode(StatusCodes.Status503ServiceUnavailable)
            : TypedResults.Text("Healthy");
    }
}
