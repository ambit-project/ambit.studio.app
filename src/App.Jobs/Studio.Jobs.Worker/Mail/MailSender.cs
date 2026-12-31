using System.Net.Sockets;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;
using Studio.Jobs.Worker.Tasks;

namespace Studio.Jobs.Worker.Mail;

/// <param name="Id">The same in each attempt, so a mail server may notice that it already has it.</param>
/// <param name="Recipient">One address.</param>
/// <param name="Subject">One line.</param>
/// <param name="Body">Plain text.</param>
/// <param name="FileName">Of the attached PDF.</param>
/// <param name="Pdf">What is attached.</param>
internal sealed record Mail(Guid Id, string Recipient, string Subject, string Body, string FileName, byte[] Pdf);

/// <summary>Gives a mail to the mail server. When it returns, the server has taken the mail.</summary>
internal sealed class MailSender(IOptions<MailOptions> options)
{
    /// <summary>For the whole conversation. Shorter than an attempt, so the reason can be written down.</summary>
    private static readonly TimeSpan Limit = TimeSpan.FromMinutes(1);

    public async Task SendAsync(Mail mail, CancellationToken cancellationToken)
    {
        using var message = Write(mail);
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limit.CancelAfter(Limit);
        await using var smtp = new SmtpClient();
        try
        {
            var server = options.Value;
            await smtp.ConnectAsync(server.Host, server.Port, server.Security, limit.Token);
            if (server.User != "")
            {
                await smtp.AuthenticateAsync(server.User, server.Password, limit.Token);
            }
            await smtp.SendAsync(message, limit.Token);
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested && Explain(exception) is { } known)
        {
            throw known;
        }
        // Without saying goodbye, which could fail after the mail has been taken. Dispose closes the connection.
    }

    private MimeMessage Write(Mail mail)
    {
        var (address, name) = (options.Value.From, options.Value.FromName);
        if (!MailboxAddress.TryParse(mail.Recipient, out var recipient))
        {
            throw WrongAddress(null);
        }
        var body = new BodyBuilder { TextBody = mail.Body };
        body.Attachments.Add(mail.FileName, mail.Pdf, new ContentType("application", "pdf"));
        var message = new MimeMessage
        {
            MessageId = $"{mail.Id}@{address[(address.IndexOf('@', StringComparison.Ordinal) + 1)..]}",
            Subject = mail.Subject,
            Body = body.ToMessageBody(),
        };
        message.From.Add(new MailboxAddress(name, address));
        message.To.Add(recipient);
        return message;
    }

    /// <summary>In our own words. The answer of the server often quotes the address.</summary>
    private static TaskFailedException? Explain(Exception exception) =>
        exception switch
        {
            // From 500 the server says that the same mail would be refused again.
            SmtpCommandException { ErrorCode: SmtpErrorCode.RecipientNotAccepted } refusal
                when (int)refusal.StatusCode >= 500 => WrongAddress(refusal),
            SmtpCommandException refusal when (int)refusal.StatusCode >= 500 => new TaskFailedException(
                "mail_refused",
                "The mail server refused this mail.",
                refusal,
                isFinal: true
            ),
            SmtpCommandException => new TaskFailedException(
                "mail_postponed",
                "The mail server did not take the mail now.",
                exception
            ),
            // A mistake in the settings. Somebody may correct it before the next attempt.
            AuthenticationException or ServiceNotAuthenticatedException => new TaskFailedException(
                "mail_sign_in",
                "The mail server did not let the application in.",
                exception
            ),
            SmtpProtocolException
            or SslHandshakeException
            or SocketException
            or IOException
            or NotSupportedException
            or TimeoutException
            or OperationCanceledException => new TaskFailedException(
                "mail_unavailable",
                "The mail server did not answer.",
                exception
            ),
            _ => null,
        };

    private static TaskFailedException WrongAddress(Exception? inner) =>
        new("mail_wrong_address", "The mail server does not accept this address.", inner, isFinal: true);
}
