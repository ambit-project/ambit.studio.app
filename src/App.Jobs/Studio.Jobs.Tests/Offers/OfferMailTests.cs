using App.Files;
using App.Files.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Studio.Jobs.Tests.Offers;

/// <summary>From the click to the mailbox of the client: one mail, whatever fails on the way.</summary>
[Collection("jobs")]
public sealed class OfferMailTests(TestDatabase database, TestBroker broker, TestStorage storage, TestMail mail)
    : IAsyncLifetime
{
    private static readonly byte[] Pdf = "%PDF-1.7 not really"u8.ToArray();

    /// <summary>No other test writes there.</summary>
    private readonly string _client = $"client-{Guid.NewGuid():N}@example.com";

    private NpgsqlConnection _admin = null!;
    private NpgsqlConnection _anna = null!;

    public async ValueTask InitializeAsync()
    {
        _admin = await database.OpenAsync("postgres");
        _anna = await database.OpenAsync("app");
        await _anna.ActAsAsync((await database.AddPersonAsync(["sales"])).Id);
        await mail.AnswerAsync(0);
    }

    public async ValueTask DisposeAsync()
    {
        await mail.AnswerAsync(0);
        await _admin.DisposeAsync();
        await _anna.DisposeAsync();
    }

    [Fact]
    public async Task TheClientGetsTheOfferAsItWasWritten()
    {
        await using var worker = StartWorker();
        var offer = await AddReadyOfferAsync();

        var task = await SendAsync(offer);
        await UntilAsync(task, "done 1");

        Assert.Equal("sent", await StatusAsync(offer));
        var sent = Assert.Single(await mail.FindAsync(_client));
        Assert.Equal("Acme sales@acme.example", $"{sent["From"]!["Name"]} {sent["From"]!["Address"]}");
        Assert.Equal("Oferta – zażółć <gęślą>", (string?)sent["Subject"]);
        Assert.Equal("Hello,\n\n  <b>łąka</b>", ((string)sent["Text"]!).ReplaceLineEndings("\n").TrimEnd());
        Assert.Equal("", (string?)sent["HTML"]);
        var attachment = Assert.Single(sent["Attachments"]!.AsArray())!;
        var number = await _anna.OneAsync<string>("select number from crm_app.offers where id = @offer", new { offer });
        Assert.Equal($"{number}.pdf application/pdf", $"{attachment["FileName"]} {attachment["ContentType"]}");
        Assert.Equal(Pdf, await mail.AttachmentAsync(sent));
        Assert.DoesNotContain(_client, worker.Log, StringComparison.Ordinal);
    }

    /// <summary>The mail has gone, but its offer cannot be changed, because somebody is changing the lead.</summary>
    [Fact]
    public async Task WhatFailsAfterTheMailDoesNotSendItAgain()
    {
        await using var worker = StartWorker();
        var offer = await AddReadyOfferAsync();
        var task = await SendAsync(offer);
        await using (var other = await database.OpenAsync("postgres"))
        {
            await using var transaction = await other.BeginTransactionAsync(TestContext.Current.CancellationToken);
            await other.ExecuteAsync(
                "select from crm.leads where id = (select lead_id from crm.offers where id = @offer) for update",
                new { offer }
            );
            await UntilAsync(task, "waiting 1");
            Assert.Equal("sent", await StatusAsync(offer));
        }

        await SkipWaitingAsync(task);
        await UntilAsync(task, "done 2");

        Assert.Single(await mail.FindAsync(_client));
        Assert.Equal(
            "sent",
            await _admin.OneAsync<string>("select status from crm.offers where id = @offer", new { offer })
        );
    }

    [Fact]
    public async Task ARefusedAddressIsToldAtOnce()
    {
        await using var worker = StartWorker();
        await mail.AnswerAsync(550);
        var offer = await AddReadyOfferAsync();

        await UntilAsync(await SendAsync(offer), "failed 1");

        Assert.Equal("approved", await StatusAsync(offer));
        Assert.Equal(
            "The mail server does not accept this address.",
            await _anna.OneAsync<string>("select mail_error from crm_app.offers where id = @offer", new { offer })
        );
        Assert.DoesNotContain(_client, worker.Log, StringComparison.Ordinal);

        await mail.AnswerAsync(0);
        await UntilAsync(await SendAsync(offer), "done 1");
        Assert.Single(await mail.FindAsync(_client));
    }

    [Fact]
    public async Task AServerThatPostponesGetsTheMailLater()
    {
        await using var worker = StartWorker();
        await mail.AnswerAsync(451);
        var offer = await AddReadyOfferAsync();

        var task = await SendAsync(offer);
        await UntilAsync(task, "waiting 1");
        Assert.Equal("sending", await StatusAsync(offer));
        Assert.Equal("mail_postponed", await ErrorAsync(task));

        await mail.AnswerAsync(0);
        await SkipWaitingAsync(task);
        await UntilAsync(task, "done 2");
        Assert.Single(await mail.FindAsync(_client));
    }

    [Fact]
    public async Task WithoutTheMailServerTheOfferIsNotSent()
    {
        var offer = await AddReadyOfferAsync();
        Guid task;
        await using (StartWorker(("MAIL_PORT", "1")))
        {
            task = await SendAsync(offer);
            await UntilAsync(task, "waiting 1");
        }
        Assert.Equal("sending", await StatusAsync(offer));
        Assert.Equal("mail_unavailable", await ErrorAsync(task));

        await using var worker = StartWorker();
        await SkipWaitingAsync(task);
        await UntilAsync(task, "done 2");

        Assert.Equal("sent", await StatusAsync(offer));
        Assert.Single(await mail.FindAsync(_client));
    }

    /// <summary>The mail was refused, and an administrator lets it be tried again when it is too late.</summary>
    [Theory]
    [InlineData("lead_closed", "The lead was closed before the mail could go.")]
    [InlineData("out_of_date", "The offer went out of date before the mail could go.")]
    public async Task ARetryThatComesTooLateSendsNothing(string code, string reason)
    {
        await using var worker = StartWorker();
        await mail.AnswerAsync(550);
        var offer = await AddReadyOfferAsync();
        var task = await SendAsync(offer);
        await UntilAsync(task, "failed 1");
        await mail.AnswerAsync(0);
        if (code == "lead_closed")
        {
            var lead = await _anna.OneAsync<Guid>(
                "select lead_id from crm_app.offers where id = @offer",
                new { offer }
            );
            await _anna.ChangeAsync(
                "crm_app.lead_lose",
                new
                {
                    id = lead,
                    reason = "Too expensive",
                    row_version = await _anna.OneAsync<long>(
                        "select row_version from crm_app.leads where id = @lead",
                        new { lead }
                    ),
                }
            );
        }
        else
        {
            await _admin.ExecuteAsync(
                """
                update crm.offer_documents set content = content || '{"valid_until": "2026-01-01"}'
                where offer_id = @offer
                """,
                new { offer }
            );
        }

        await using var adam = await database.OpenAsync("app");
        await adam.ActAsAsync((await database.AddPersonAsync(["admin"])).Id);
        await adam.ExecuteAsync("call jobs_app.task_retry(@task)", new { task });
        await UntilAsync(task, "failed 2");

        Assert.Equal(code, await ErrorAsync(task));
        Assert.Equal(
            reason,
            await _anna.OneAsync<string>("select mail_error from crm_app.offers where id = @offer", new { offer })
        );
        Assert.Empty(await mail.FindAsync(_client));
    }

    private TestWorker StartWorker(params (string Name, string Value)[] settings) =>
        new(database, broker, [.. storage.Settings, .. mail.Settings, .. settings], _ => { });

    /// <summary>With a file. The service that draws is not in these tests.</summary>
    private async Task<Guid> AddReadyOfferAsync()
    {
        var offer = await _anna.AddApprovedOfferAsync(await _anna.AddCompanyAsync("Acme"));
        var document = await _admin.DocumentAsync(offer);
        await using var services = Storage();
        await services
            .GetRequiredService<FileStore>()
            .SaveAsync($"offers/{document}", new(Pdf, "application/pdf"), TestContext.Current.CancellationToken);
        await _anna.ExecuteAsync(
            "call crm_internal.offer_document_drawn(@document, @size, sha256(@pdf))",
            new
            {
                document,
                size = Pdf.Length,
                pdf = Pdf,
            }
        );
        return offer;
    }

    /// <summary>Returns the task.</summary>
    private async Task<Guid> SendAsync(Guid offer)
    {
        await _anna.StepAsync(
            "offer_send",
            offer,
            new()
            {
                ["recipient"] = _client,
                ["subject"] = "Oferta – zażółć <gęślą>",
                ["body"] = "Hello,\n\n  <b>łąka</b>",
            }
        );
        return await _admin.OneAsync<Guid>(
            """
            select t.id from jobs.tasks t join crm.offer_mails m on m.id = t.subject_id
            join crm.offer_documents d on d.id = m.document_id
            where d.offer_id = @offer order by t.id desc limit 1
            """,
            new { offer }
        );
    }

    private Task<string> StatusAsync(Guid offer) =>
        _anna.OneAsync<string>("select status from crm_app.offers where id = @offer", new { offer });

    private Task<string> ErrorAsync(Guid task) =>
        _admin.OneAsync<string>(
            "select error_code from jobs.task_runs where task_id = @task order by attempt desc limit 1",
            new { task }
        );

    private Task UntilAsync(Guid task, string state) =>
        Support.Tasks.UntilAsync(async () =>
            await _admin.OneAsync<string>(
                "select status || ' ' || attempts from jobs.tasks where id = @task",
                new { task }
            ) == state
        );

    private Task SkipWaitingAsync(Guid task) =>
        _admin.ExecuteAsync(
            "update jobs.tasks set send_at = now(), due_at = least(due_at, now()) where id = @task",
            new { task }
        );

    private ServiceProvider Storage()
    {
        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(
            new ConfigurationBuilder()
                .AddInMemoryCollection(storage.Settings.ToDictionary(pair => pair.Name, string? (pair) => pair.Value))
                .Build()
        );
        services.AddLogging();
        services.AddFiles();
        return services.BuildServiceProvider();
    }
}
