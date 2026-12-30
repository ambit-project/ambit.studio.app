using Npgsql;

namespace Studio.Crm.Tests.Offers;

/// <summary>What approving freezes, and which files are deleted when. The worker is not here.</summary>
public sealed class OfferDocumentTests(TestDatabase database) : IAsyncLifetime
{
    private SalesPerson _anna = null!;
    private NpgsqlConnection _admin = null!;

    public async ValueTask InitializeAsync()
    {
        _anna = await SalesPerson.StartAsync(database);
        _admin = await database.OpenAsync("postgres");
        await _admin.ActAsAsync(_anna.Id);
    }

    public async ValueTask DisposeAsync()
    {
        await _anna.DisposeAsync();
        await _admin.DisposeAsync();
    }

    [Fact]
    public async Task ApprovingFreezesWhatIsPrintedAndOrdersThePdf()
    {
        var company = await _anna.AddCompanyAsync("Acme");
        var logo = await AddLogoAsync(company);
        var offer = await _anna.AddOfferAsync(await _anna.AddLeadAsync(company), "draft", 1500.5m);
        Assert.Equal("", await PdfAsync(offer));

        await _anna.OfferAsync("offer_approve", offer);
        await _anna.Crm.CallAsync(
            "crm_app.company_update",
            ("id", company),
            ("name", "Another"),
            ("country_code", "PL"),
            ("row_version", await _anna.VersionAsync("companies", company))
        );
        await AddLogoAsync(company);

        Assert.Equal("preparing", await PdfAsync(offer));
        Assert.Equal(
            $"Acme A page 1500.5 {logo}",
            await _admin.OneAsync(
                $"""
                select concat_ws(' ', content #>> '[[company,name]]', content #>> '[[lines,0,description]]',
                                 trim_scale((content ->> 'net')::numeric), logo_key)
                from crm.offer_documents where offer_id = '{offer}'
                """.Replace("[[", "{", StringComparison.Ordinal).Replace("]]", "}", StringComparison.Ordinal)
            )
        );
        Assert.Equal(["offer_pdf"], await TasksAsync(await DocumentAsync(offer)));
        // The offer is still printed with it.
        Assert.Empty(await TasksAsync(logo));
    }

    [Fact]
    public async Task BackToADraftTheFilesAreDeleted()
    {
        var company = await _anna.AddCompanyAsync();
        var logo = await AddLogoAsync(company);
        var offer = await _anna.AddOfferAsync(await _anna.AddLeadAsync(company), "approved");
        var document = await DocumentAsync(offer);
        await _anna.Crm.CallAsync("crm_app.company_logo_remove", ("company_id", company));
        Assert.Empty(await TasksAsync(logo));

        await _anna.OfferAsync("offer_reopen", offer);

        Assert.Equal("", await PdfAsync(offer));
        Assert.Equal(["offer_pdf", "offer_file_delete"], await TasksAsync(document));
        Assert.Equal(["company_logo_delete"], await TasksAsync(logo));

        // The worker was drawing it all the time.
        await DrawnAsync(document);
        Assert.Equal(["offer_pdf", "offer_file_delete", "offer_file_delete"], await TasksAsync(document));

        await _anna.OfferAsync("offer_approve", offer);
        Assert.NotEqual(document, await DocumentAsync(offer));
        Assert.Equal("preparing", await PdfAsync(offer));
    }

    [Fact]
    public async Task ALogoInUseIsNotDeletedWithTheDocument()
    {
        var company = await _anna.AddCompanyAsync();
        var logo = await AddLogoAsync(company);
        var offer = await _anna.AddOfferAsync(await _anna.AddLeadAsync(company), "approved");

        await _anna.OfferAsync("offer_reopen", offer);

        Assert.Empty(await TasksAsync(logo));
    }

    [Fact]
    public async Task OnlyWhoSeesTheOfferGetsTheFile()
    {
        await using var piotr = await SalesPerson.StartAsync(database);
        var offer = await _anna.AddOfferAsync(await _anna.AddLeadAsync(), "approved");
        var document = await DocumentAsync(offer);
        Assert.Empty(await FilesAsync(_anna));

        await DrawnAsync(document);

        Assert.Equal("ready", await PdfAsync(offer));
        Assert.Equal([document.ToString()], await FilesAsync(_anna));
        Assert.Empty(await FilesAsync(piotr));

        Task<List<string>> FilesAsync(SalesPerson person) =>
            person.Crm.RowsAsync($"select document_id::text from crm_internal.offer_file('{offer}')");
    }

    [Fact]
    public async Task WhenTheWorkerGivesUpThePersonLearnsWhy()
    {
        var offer = await _anna.AddOfferAsync(await _anna.AddLeadAsync(), "approved");
        var task = await _admin.OneAsync(
            $"select id::text from jobs.tasks where subject_id = '{await DocumentAsync(offer)}'"
        );

        var attempt = 0;
        await FailAsync(isFinal: false);
        Assert.Equal("preparing", await PdfAsync(offer));
        await FailAsync(isFinal: true);
        Assert.Equal("failed Why", await PdfAsync(offer));

        async Task FailAsync(bool isFinal)
        {
            await _admin.ExecuteAsync(
                $"update jobs.tasks set due_at = now(), status = 'published' where id = '{task}'"
            );
            var run = await _admin.OneAsync(
                $"select run_id::text from jobs_internal.task_start('{task}', {attempt++})"
            );
            await _admin.ExecuteAsync($"call jobs_internal.task_fail('{run}', 'code', 'Why', {isFinal})");
        }
    }

    [Fact]
    public async Task ALogoNeedsACompanyAndThePermission()
    {
        await using var delivery = await SalesPerson.StartAsync(database, "delivery");
        var company = await _anna.AddCompanyAsync();

        await _anna.Crm.AssertRefusedAsync("U1403", "call crm_internal.company_logo_set(uuidv7(), uuidv7())");
        await delivery.Crm.AssertRefusedAsync("U1300", $"call crm_internal.company_logo_set('{company}', uuidv7())");
        // Without a logo there is nothing to remove, and that is fine.
        await _anna.Crm.CallAsync("crm_app.company_logo_remove", ("company_id", company));
    }

    private async Task<Guid> AddLogoAsync(Guid company)
    {
        var key = Guid.CreateVersion7();
        await _anna.Crm.ExecuteAsync($"call crm_internal.company_logo_set('{company}', '{key}')");
        Assert.Equal(
            key.ToString(),
            await _anna.Crm.OneAsync($"select logo_key::text from crm_app.companies where id = '{company}'")
        );
        return key;
    }

    /// <summary>As the worker says it.</summary>
    private Task DrawnAsync(Guid document) =>
        _anna.Crm.ExecuteAsync($"call crm_internal.offer_document_drawn('{document}', 10, sha256('x'))");

    private Task<string> PdfAsync(Guid offer) =>
        _anna.Crm.OneAsync($"select concat_ws(' ', pdf_status, pdf_error) from crm_app.offers where id = '{offer}'");

    private async Task<Guid> DocumentAsync(Guid offer) =>
        Guid.Parse(await _admin.OneAsync($"select id::text from crm.offer_documents where offer_id = '{offer}'"));

    private Task<List<string>> TasksAsync(Guid subject) =>
        _admin.RowsAsync($"select kind from jobs.tasks where subject_id = '{subject}' order by id");
}
