using System.ComponentModel.DataAnnotations;
using MailKit.Security;

namespace Studio.Jobs.Worker.Mail;

// ReSharper disable AutoPropertyCanBeMadeGetOnly.Global - filled from the configuration.

/// <summary>The mail server, and who writes. An answer of a client goes to the same address.</summary>
internal sealed class MailOptions : IValidatableObject
{
    [ConfigurationKeyName("MAIL_HOST")]
    [Required]
    public string Host { get; init; } = "";

    [ConfigurationKeyName("MAIL_PORT")]
    [Range(1, 65535)]
    public int Port { get; init; } = 587;

    /// <summary>StartTls, SslOnConnect, or None for a server on the same computer.</summary>
    [ConfigurationKeyName("MAIL_SECURITY")]
    public SecureSocketOptions Security { get; init; } = SecureSocketOptions.StartTls;

    /// <summary>Empty when the server does not ask.</summary>
    [ConfigurationKeyName("MAIL_USER")]
    public string User { get; init; } = "";

    [ConfigurationKeyName("MAIL_PASSWORD")]
    public string Password { get; init; } = "";

    [ConfigurationKeyName("MAIL_FROM")]
    [Required, EmailAddress]
    public string From { get; init; } = "";

    [ConfigurationKeyName("MAIL_FROM_NAME")]
    public string FromName { get; init; } = "";

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (User != "" && Security is SecureSocketOptions.None or SecureSocketOptions.StartTlsWhenAvailable)
        {
            yield return new ValidationResult(
                "MAIL_USER needs MAIL_SECURITY StartTls or SslOnConnect, or the password could be read on the way."
            );
        }
    }
}
