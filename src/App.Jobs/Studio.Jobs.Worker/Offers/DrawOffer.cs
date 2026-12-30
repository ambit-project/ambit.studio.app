using System.Security.Cryptography;
using App.Files;
using Studio.Jobs.Worker.Tasks;

namespace Studio.Jobs.Worker.Offers;

/// <summary>
/// The PDF of an approved offer. The same document always has the same file, so another attempt writes over the earlier one.
/// </summary>
internal sealed class DrawOffer(OfferDocuments documents, OfferTemplate template, PdfClient pdf, FileStore files)
    : ITaskHandler
{
    public string Kind => "offer_pdf";

    public async Task<SaveResult> RunAsync(StartedTask task, CancellationToken cancellationToken)
    {
        var id = task.SubjectId;
        if (await documents.FindAsync(id, cancellationToken) is not { } document)
        {
            // An earlier attempt may have left a file, and this orders to delete it.
            return (connection, token) => OfferDocuments.MarkDrawnAsync(connection, id, 0, [], token);
        }

        var logo = document.LogoKey is { } key
            ? await files.FindAsync(FilePaths.Logo(key), cancellationToken)
                ?? throw new TaskFailedException("logo_missing", "The logo of the company is not in the storage.")
            : null;
        var html = await template.WriteAsync(document.Content, logo);
        var content = await pdf.DrawAsync(html, document.CreatedAt, cancellationToken);
        await files.SaveAsync(FilePaths.Offer(id), new StoredFile(content, "application/pdf"), cancellationToken);
        var sha256 = SHA256.HashData(content);
        return (connection, token) => OfferDocuments.MarkDrawnAsync(connection, id, content.Length, sha256, token);
    }
}
