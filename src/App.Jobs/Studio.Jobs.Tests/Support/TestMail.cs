using System.Globalization;
using System.Text.Json.Nodes;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;

namespace Studio.Jobs.Tests.Support;

/// <summary>A mail server that keeps what it gets, and refuses when a test wants it to.</summary>
public sealed class TestMail : IAsyncLifetime
{
    private readonly IContainer _mailpit = new ContainerBuilder("axllent/mailpit:v1.35.1")
        .WithEnvironment("MP_ENABLE_CHAOS", "true")
        .WithPortBinding(1025, assignRandomHostPort: true)
        .WithPortBinding(8025, assignRandomHostPort: true)
        .WithWaitStrategy(
            Wait.ForUnixContainer().UntilHttpRequestIsSucceeded(request => request.ForPort(8025).ForPath("/readyz"))
        )
        .Build();

    private readonly HttpClient _http = new();

    /// <summary>For the configuration of the program.</summary>
    public (string Name, string Value)[] Settings =>
        [
            ("MAIL_HOST", _mailpit.Hostname),
            ("MAIL_PORT", _mailpit.GetMappedPublicPort(1025).ToString(CultureInfo.InvariantCulture)),
            ("MAIL_SECURITY", "None"),
            ("MAIL_FROM_NAME", "Acme"),
        ];

    public async ValueTask InitializeAsync()
    {
        await _mailpit.StartAsync();
        _http.BaseAddress = new Uri($"http://{_mailpit.Hostname}:{_mailpit.GetMappedPublicPort(8025)}/api/v1/");
    }

    public ValueTask DisposeAsync()
    {
        _http.Dispose();
        return _mailpit.DisposeAsync();
    }

    /// <summary>What it answers to each address from now on. Zero is a yes.</summary>
    public async Task AnswerAsync(int code)
    {
        using var answer = await _http.PutAsJsonAsync(
            "chaos",
            new { Recipient = new { ErrorCode = code == 0 ? 451 : code, Probability = code == 0 ? 0 : 100 } },
            TestContext.Current.CancellationToken
        );
        answer.EnsureSuccessStatusCode();
    }

    /// <summary>All mails to this address.</summary>
    public async Task<List<JsonNode>> FindAsync(string recipient)
    {
        var found = await ReadAsync($"search?query=to:{recipient}");
        var mails = new List<JsonNode>();
        foreach (var mail in found["messages"]!.AsArray())
        {
            mails.Add(await ReadAsync($"message/{mail!["ID"]}"));
        }
        return mails;
    }

    public Task<byte[]> AttachmentAsync(JsonNode mail) =>
        _http.GetByteArrayAsync(
            new Uri($"message/{mail["ID"]}/part/{mail["Attachments"]![0]!["PartID"]}", UriKind.Relative),
            TestContext.Current.CancellationToken
        );

    private async Task<JsonNode> ReadAsync(string address) =>
        (await _http.GetFromJsonAsync<JsonNode>(address, TestContext.Current.CancellationToken))!;
}
