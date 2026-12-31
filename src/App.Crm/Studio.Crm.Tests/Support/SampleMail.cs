namespace Studio.Crm.Tests.Support;

/// <summary>What a person writes in the window before sending.</summary>
internal static class SampleMail
{
    public static Dictionary<string, object?> With(
        string recipient = "jan@client.example",
        string subject = "Our offer",
        string body = "Hello"
    ) =>
        new()
        {
            ["recipient"] = recipient,
            ["subject"] = subject,
            ["body"] = body,
        };
}
