using App.Files;
using Studio.Jobs.Worker.Mail;
using Studio.Jobs.Worker.Tasks;

namespace Studio.Jobs.Worker.Offers;

/// <summary>
/// The mail with the PDF. That the mail server took it is saved before the end of the task, so another attempt only completes
/// the offer. A worker that dies between these two sends the mail again, and SMTP gives no way to avoid it.
/// </summary>
internal sealed class SendOffer(OfferMails mails, FileStore files, MailSender sender) : ITaskHandler
{
    public string Kind => "offer_mail";

    public async Task<SaveResult> RunAsync(StartedTask task, CancellationToken cancellationToken)
    {
        var id = task.SubjectId;
        if (await mails.FindAsync(id, cancellationToken) is not { } mail)
        {
            return (_, _) => Task.CompletedTask;
        }
        if (!mail.IsSent)
        {
            RefuseWhenTooLate(mail);
            var pdf = await files.FindAsync(FilePaths.Offer(mail.DocumentId), cancellationToken)
                ?? throw new TaskFailedException("file_missing", "The PDF of the offer is not in the storage.");
            await sender.SendAsync(
                new(id, mail.Recipient, mail.Subject, mail.Body, $"{mail.Number}.pdf", pdf.Content),
                cancellationToken
            );
            await mails.MarkAcceptedAsync(id);
        }
        return (connection, token) => OfferMails.MarkSentAsync(connection, id, token);
    }

    /// <summary>The click was right then, but the mail has waited for the server, or for somebody to try it again.</summary>
    private static void RefuseWhenTooLate(OfferMails.OfferMail mail)
    {
        if (mail.Obstacle is not { } obstacle)
        {
            return;
        }
        var description =
            obstacle == "lead_closed"
                ? "The lead was closed before the mail could go."
                : "The offer went out of date before the mail could go.";
        throw new TaskFailedException(obstacle, description, isFinal: true);
    }
}
