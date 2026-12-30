using System.Globalization;
using System.Net;
using System.Text;
using Studio.Jobs.Worker.Tasks;

namespace Studio.Jobs.Worker.Offers;

/// <summary>Asks the service that draws. It gets everything in one HTML document, and reads nothing by itself.</summary>
internal sealed class PdfClient(IHttpClientFactory clients)
{
    public const string Name = "pdf";

    private const string MissingCharacter = "font.missing-glyph";

    private sealed record Refusal(string[]? Codes);

    /// <param name="html">With its pictures inside.</param>
    /// <param name="createdAt">Written in the PDF, so the same document always gives the same file.</param>
    /// <param name="cancellationToken">Of the attempt.</param>
    public async Task<byte[]> DrawAsync(string html, DateTime createdAt, CancellationToken cancellationToken)
    {
        var created = Uri.EscapeDataString(createdAt.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture));
        using var http = clients.CreateClient(Name);
        using var content = new StringContent(html, Encoding.UTF8, "text/html");
        try
        {
            using var answer = await http.PostAsync(
                new Uri($"/pdf?created={created}", UriKind.Relative),
                content,
                cancellationToken
            );
            if (answer.StatusCode == HttpStatusCode.UnprocessableEntity)
            {
                throw Refused(await answer.Content.ReadFromJsonAsync<Refusal>(cancellationToken));
            }
            answer.EnsureSuccessStatusCode();
            return await answer.Content.ReadAsByteArrayAsync(cancellationToken);
        }
        catch (Exception exception)
            when (exception is HttpRequestException or TaskCanceledException
                && !cancellationToken.IsCancellationRequested
            )
        {
            throw new TaskFailedException("pdf_unavailable", "The service that draws PDF did not answer.", exception);
        }
    }

    /// <summary>The same document would be refused again.</summary>
    private static TaskFailedException Refused(Refusal? refusal) =>
        refusal?.Codes?.Contains(MissingCharacter) == true
            ? new TaskFailedException(
                "pdf_missing_character",
                "The offer has a character that cannot be printed, e.g. an emoji. Take it back to a draft and remove it.",
                isFinal: true
            )
            : new TaskFailedException("pdf_refused", "The document could not be drawn.", isFinal: true);
}
