using System.Net;
using System.Security.Cryptography;
using System.Text;
using App.Files;
using App.Files.Testing;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Studio.Jobs.Tests.Offers;

/// <summary>From approving an offer to its file, with the real program that draws and a real storage.</summary>
[Collection("jobs")]
public sealed class OfferPdfTests(TestDatabase database, TestBroker broker, TestStorage storage, TestPdf pdf)
    : IAsyncLifetime
{
    /// <summary>One transparent pixel.</summary>
    private static readonly byte[] Logo = Convert.FromBase64String(
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg=="
    );

    private NpgsqlConnection _admin = null!;
    private NpgsqlConnection _anna = null!;
    private FileStore _files = null!;
    private Func<Task> _beforeDrawing = () => Task.CompletedTask;

    public async ValueTask InitializeAsync()
    {
        _admin = await database.OpenAsync("postgres");
        _anna = await database.OpenAsync("app");
        await _anna.ActAsAsync((await database.AddPersonAsync(["sales"])).Id);
    }

    public async ValueTask DisposeAsync()
    {
        await _admin.DisposeAsync();
        await _anna.DisposeAsync();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task AnApprovedOfferGetsItsPdfAndLosesItAsADraft(bool hasLogo)
    {
        await using var worker = StartWorker();
        var company = await AddCompanyAsync("Zażółć sp. z o.o.");
        var logo = Guid.CreateVersion7();
        if (hasLogo)
        {
            await _files.SaveAsync(
                $"logos/{logo}",
                new(Logo, PictureHeader.Png),
                TestContext.Current.CancellationToken
            );
            await _anna.ExecuteAsync($"call crm_internal.company_logo_set('{company}', '{logo}')");
        }
        var (offer, document) = await ApproveAsync(company);

        await UntilPdfAsync(offer, "ready");

        var file = await FindAsync($"offers/{document}");
        Assert.Equal("application/pdf", file!.ContentType);
        Assert.StartsWith("%PDF", Encoding.ASCII.GetString(file.Content[..8]), StringComparison.Ordinal);
        Assert.Equal(
            $"{file.Content.Length} {Convert.ToHexStringLower(SHA256.HashData(file.Content))}",
            await _admin.OneAsync(
                $"select size || ' ' || encode(sha256, 'hex') from crm.offer_documents where id = '{document}'"
            )
        );

        await _anna.CallAsync("crm_app.company_logo_remove", ("company_id", company));
        await StepAsync("offer_reopen", offer);
        await UntilDoneAsync(document, 2);
        Assert.Null(await FindAsync($"offers/{document}"));
        await UntilDoneAsync(logo, hasLogo ? 1 : 0);
        Assert.Null(await FindAsync($"logos/{logo}"));
    }

    [Fact]
    public async Task ADraftAgainWhileDrawingLeavesNoFile()
    {
        await using var worker = StartWorker();
        // The order is saved before the test knows the offer.
        var approved = new TaskCompletionSource<Guid>();
        _beforeDrawing = async () => await StepAsync("offer_reopen", await approved.Task);
        var (offer, document) = await ApproveAsync(await AddCompanyAsync("Acme"));
        approved.SetResult(offer);

        // Drawing, and two orders to delete: one from the draft, and one when the file came after it.
        await UntilDoneAsync(document, 3);

        Assert.Null(await FindAsync($"offers/{document}"));
        Assert.Equal("", await PdfStatusAsync(offer));
    }

    [Fact]
    public async Task ACharacterThatCannotBePrintedIsToldAtOnce()
    {
        await using var worker = StartWorker();
        var (offer, document) = await ApproveAsync(await AddCompanyAsync("Rocket 🚀"));

        await UntilPdfAsync(offer, "failed");

        Assert.Contains(
            "emoji",
            await _anna.OneAsync($"select pdf_error from crm_app.offers where id = '{offer}'"),
            StringComparison.Ordinal
        );
        Assert.Equal(
            "1",
            await _admin.OneAsync($"select attempts::text from jobs.tasks where subject_id = '{document}'")
        );
        Assert.DoesNotContain("Rocket", worker.Log, StringComparison.Ordinal);
    }

    [Fact]
    public async Task WithoutTheServiceThatDrawsThereIsAnotherAttempt()
    {
        await using var worker = StartWorker();
        _beforeDrawing = () => throw new HttpRequestException("No connection.");
        var (offer, document) = await ApproveAsync(await AddCompanyAsync("Acme"));

        await Support.Tasks.UntilAsync(async () =>
            (
                await _admin.RowsAsync(
                    $"""
                    select error_code from jobs.task_runs r join jobs.tasks t on t.id = r.task_id
                    where t.subject_id = '{document}' and error_code is not null
                    """
                )
            )
                is ["pdf_unavailable"]
        );
        Assert.Equal("preparing", await PdfStatusAsync(offer));

        _beforeDrawing = () => Task.CompletedTask;
        await _admin.ExecuteAsync(
            $"update jobs.tasks set send_at = now(), due_at = least(due_at, now()) where subject_id = '{document}'"
        );
        await UntilPdfAsync(offer, "ready");
    }

    /// <summary>The document could otherwise make the service ask other computers, or read its files.</summary>
    [Theory]
    [InlineData("<img src='http://127.0.0.1:1/x.png' alt='secret'>")]
    [InlineData("<img src='file:///etc/hostname' alt='secret'>")]
    public async Task ADocumentReadsNothingFromOutside(string html)
    {
        using var client = pdf.CreateClient();
        using var content = new StringContent($"<!doctype html><title>x</title>{html}", Encoding.UTF8, "text/html");

        using var answer = await client.PostAsync(
            new Uri("/pdf?created=2026-12-30T12:00:00Z", UriKind.Relative),
            content,
            TestContext.Current.CancellationToken
        );

        Assert.Equal(HttpStatusCode.UnprocessableEntity, answer.StatusCode);
        // Only codes, and nothing of the document.
        Assert.Matches(
            """^\{"codes":\["[a-z.\-]+"(,"[a-z.\-]+")*\]\}$""",
            await answer.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)
        );
    }

    private TestWorker StartWorker() => new(database, broker, storage.Settings, services =>
        {
            services
                .AddHttpClient("pdf")
                .ConfigurePrimaryHttpMessageHandler(() => new Before(this) { InnerHandler = pdf.CreateHandler() });
            services.AddHostedService(provider =>
            {
                _files = provider.GetRequiredService<FileStore>();
                return new Nothing();
            });
        });

    private async Task<Guid> AddCompanyAsync(string name) =>
        (Guid)(await _anna.CallAsync("crm_app.company_create", ("name", name), ("id", null)))["p_id"]!;

    private async Task<(Guid Offer, Guid Document)> ApproveAsync(Guid company)
    {
        var lead = (Guid)
            (
                await _anna.CallAsync(
                    "crm_app.lead_create",
                    ("company_id", company),
                    ("title", "A new page"),
                    ("estimated_value", 1m),
                    ("id", null)
                )
            )["p_id"]!;
        var offer = (Guid)
            (
                await _anna.CallAsync(
                    "crm_app.offer_create",
                    ("lead_id", lead),
                    ("valid_until", DateOnly.FromDateTime(DateTime.UtcNow.AddDays(30))),
                    ("id", null)
                )
            )["p_id"]!;
        await _anna.CallAsync(
            "crm_app.offer_line_add",
            ("offer_id", offer),
            ("description", "Pages"),
            ("quantity", 1.5m),
            ("unit_price", 100m),
            ("row_version", await VersionAsync(offer)),
            ("id", null)
        );
        await StepAsync("offer_approve", offer);
        return (
            offer,
            Guid.Parse(await _admin.OneAsync($"select id::text from crm.offer_documents where offer_id = '{offer}'"))
        );
    }

    private async Task StepAsync(string procedure, Guid offer) =>
        await _anna.CallAsync($"crm_app.{procedure}", ("id", offer), ("row_version", await VersionAsync(offer)));

    private async Task<long> VersionAsync(Guid offer) =>
        long.Parse(
            await _anna.OneAsync($"select row_version::text from crm_app.offers where id = '{offer}'"),
            System.Globalization.CultureInfo.InvariantCulture
        );

    private Task<string> PdfStatusAsync(Guid offer) =>
        _anna.OneAsync($"select coalesce(pdf_status, '') from crm_app.offers where id = '{offer}'");

    private Task UntilPdfAsync(Guid offer, string status) =>
        Support.Tasks.UntilAsync(async () => await PdfStatusAsync(offer) == status);

    /// <summary>All tasks about it are done, and there are so many.</summary>
    private Task UntilDoneAsync(Guid subject, int count) =>
        Support.Tasks.UntilAsync(async () =>
            await _admin.OneAsync(
                $"select count(*) filter (where status = 'done') || '/' || count(*) from jobs.tasks where subject_id = '{subject}'"
            ) == $"{count}/{count}"
        );

    private Task<StoredFile?> FindAsync(string key) => _files.FindAsync(key, TestContext.Current.CancellationToken);

    private sealed class Before(OfferPdfTests test) : DelegatingHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken
        )
        {
            await test._beforeDrawing();
            return await base.SendAsync(request, cancellationToken);
        }
    }

    private sealed class Nothing : Microsoft.Extensions.Hosting.IHostedService
    {
        public Task StartAsync(CancellationToken cancellationToken) => Task.CompletedTask;

        public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
