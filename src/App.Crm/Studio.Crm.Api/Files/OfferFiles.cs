using App.Files;
using Dapper;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Net.Http.Headers;
using Npgsql;
using Studio.Shared.Database;
using Studio.Shared.Sessions;

namespace Studio.Crm.Api.Files;

/// <summary>The PDF of an offer. The database says whether this person may have it, so an offer of somebody else does not exist.</summary>
internal static class OfferFiles
{
    private sealed record OfferFile(Guid DocumentId, string Number);

    public static void Map(IEndpointRouteBuilder api) => api.MapGet("/offer-files/{offerId:guid}", ReadAsync);

    private static async Task<Results<FileContentHttpResult, NotFound>> ReadAsync(
        Guid offerId,
        CurrentUser user,
        HttpResponse response,
        NpgsqlDataSource db,
        FileStore files,
        CancellationToken cancellationToken
    )
    {
        var found = await db.RunAsAsync(
            user.Id,
            connection =>
                connection.QuerySingleOrDefaultAsync<OfferFile>(
                    new CommandDefinition(
                        "select document_id, number from crm_internal.offer_file(@offerId)",
                        new { offerId },
                        cancellationToken: cancellationToken
                    )
                ),
            cancellationToken
        );
        if (found is null || await files.FindAsync($"offers/{found.DocumentId}", cancellationToken) is not { } pdf)
        {
            return TypedResults.NotFound();
        }
        // The same address gives another file after the offer was a draft again.
        response.Headers[HeaderNames.CacheControl] = "private, no-store";
        return TypedResults.File(pdf.Content, pdf.ContentType, $"{found.Number}.pdf");
    }
}
