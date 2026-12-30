using Dapper;
using Npgsql;

namespace Studio.Jobs.Worker.Offers;

/// <summary>What the CRM says about the document of an offer.</summary>
internal sealed class OfferDocuments(NpgsqlDataSource db)
{
    /// <param name="Content">JSON with everything that is printed.</param>
    /// <param name="LogoKey">Of the company, if it had a logo.</param>
    /// <param name="CreatedAt">When the offer was approved.</param>
    public sealed record OfferDocument(string Content, Guid? LogoKey, DateTime CreatedAt);

    /// <summary>Null when the offer is a draft again.</summary>
    public async Task<OfferDocument?> FindAsync(Guid id, CancellationToken cancellationToken)
    {
        await using var connection = await db.OpenConnectionAsync(cancellationToken);
        return await connection.QuerySingleOrDefaultAsync<OfferDocument>(
            new CommandDefinition(
                "select content, logo_key, created_at from crm_internal.offer_document_read(@id)",
                new { id },
                cancellationToken: cancellationToken
            )
        );
    }

    /// <summary>When the offer is a draft again, this orders to delete the file.</summary>
    public static Task MarkDrawnAsync(
        NpgsqlConnection connection,
        Guid id,
        int size,
        byte[] sha256,
        CancellationToken cancellationToken
    ) =>
        connection.ExecuteAsync(
            new CommandDefinition(
                "call crm_internal.offer_document_drawn(@id, @size, @sha256)",
                new
                {
                    id,
                    size,
                    sha256,
                },
                cancellationToken: cancellationToken
            )
        );
}
