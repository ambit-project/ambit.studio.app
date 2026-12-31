using Dapper;
using Npgsql;

namespace Studio.Jobs.Worker.Offers;

/// <summary>What the CRM says about a mail with an offer.</summary>
internal sealed class OfferMails(NpgsqlDataSource db)
{
    private const int Attempts = 4;

    /// <param name="DocumentId">The PDF to attach.</param>
    /// <param name="Number">Of the offer.</param>
    /// <param name="Recipient">Where to.</param>
    /// <param name="Subject">As the person has written it.</param>
    /// <param name="Body">As the person has written it.</param>
    /// <param name="IsSent">The mail server already has it.</param>
    /// <param name="Obstacle">Why it should not go any more, or null.</param>
    public sealed record OfferMail(
        Guid DocumentId,
        string Number,
        string Recipient,
        string Subject,
        string Body,
        bool IsSent,
        string? Obstacle
    );

    /// <summary>Null when it is not needed any more.</summary>
    public async Task<OfferMail?> FindAsync(Guid id, CancellationToken cancellationToken)
    {
        await using var connection = await db.OpenConnectionAsync(cancellationToken);
        return await connection.QuerySingleOrDefaultAsync<OfferMail>(
            new CommandDefinition(
                """
                select document_id, number, recipient, subject, body, is_sent, obstacle
                from crm_internal.offer_mail_read(@id)
                """,
                new { id },
                cancellationToken: cancellationToken
            )
        );
    }

    /// <summary>
    /// The only trace that the mail has gone. It is not interrupted, and tried again, because without it the client would get a
    /// second mail.
    /// </summary>
    public async Task MarkAcceptedAsync(Guid id)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                await using var connection = await db.OpenConnectionAsync(CancellationToken.None);
                await connection.ExecuteAsync("call crm_internal.offer_mail_accepted(@id)", new { id });
                return;
            }
            catch (NpgsqlException) when (attempt < Attempts)
            {
                await Task.Delay(TimeSpan.FromSeconds(attempt), CancellationToken.None);
            }
        }
    }

    /// <summary>The offer is sent, if the person who clicked still sees it.</summary>
    public static Task MarkSentAsync(NpgsqlConnection connection, Guid id, CancellationToken cancellationToken) =>
        connection.ExecuteAsync(
            new CommandDefinition(
                "call crm_internal.offer_mail_sent(@id)",
                new { id },
                cancellationToken: cancellationToken
            )
        );
}
