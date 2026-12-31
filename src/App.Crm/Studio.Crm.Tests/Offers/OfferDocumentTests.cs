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
        await _anna.Crm.ChangeAsync(
            "crm_app.company_update",
            new
            {
                id = company,
                name = "Another",
                country_code = "PL",
                row_version = await _anna.VersionAsync("companies", company),
            }
        );
        await AddLogoAsync(company);

        Assert.Equal("preparing", await PdfAsync(offer));
        Assert.Equal(
            $"Acme A page 1500.5 {logo}",
            await _admin.OneAsync<string>(
                """
                select concat_ws(' ', content #>> '{company,name}', content #>> '{lines,0,description}',
                                 trim_scale((content ->> 'net')::numeric), logo_key)
                from crm.offer_documents where offer_id = @offer
                """,
                new { offer }
            )
        );
        Assert.Equal(["offer_pdf"], await TasksAsync(await _admin.DocumentAsync(offer)));
        // The offer is still printed with it.
        Assert.Empty(await TasksAsync(logo));
    }

    [Fact]
    public async Task BackToADraftTheFilesAreDeleted()
    {
        var company = await _anna.AddCompanyAsync();
        var logo = await AddLogoAsync(company);
        var offer = await _anna.AddOfferAsync(await _anna.AddLeadAsync(company), "approved");
        var document = await _admin.DocumentAsync(offer);
        await _anna.Crm.CallAsync("crm_app.company_logo_remove", new { company_id = company });
        Assert.Empty(await TasksAsync(logo));

        await _anna.OfferAsync("offer_reopen", offer);

        Assert.Equal("", await PdfAsync(offer));
        Assert.Equal(["offer_pdf", "offer_file_delete"], await TasksAsync(document));
        Assert.Equal(["company_logo_delete"], await TasksAsync(logo));

        // The worker was drawing it all the time.
        await _anna.Crm.DrawnAsync(document);
        Assert.Equal(["offer_pdf", "offer_file_delete", "offer_file_delete"], await TasksAsync(document));

        await _anna.OfferAsync("offer_approve", offer);
        Assert.NotEqual(document, await _admin.DocumentAsync(offer));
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
        var document = await _admin.DocumentAsync(offer);
        Assert.Empty(await FilesAsync(_anna));

        await _anna.Crm.DrawnAsync(document);

        Assert.Equal("ready", await PdfAsync(offer));
        Assert.Equal([document], await FilesAsync(_anna));
        Assert.Empty(await FilesAsync(piotr));

        Task<List<Guid>> FilesAsync(SalesPerson person) =>
            person.Crm.RowsAsync<Guid>("select document_id from crm_internal.offer_file(@offer)", new { offer });
    }

    [Fact]
    public async Task WhenTheWorkerGivesUpThePersonLearnsWhy()
    {
        var offer = await _anna.AddOfferAsync(await _anna.AddLeadAsync(), "approved");
        var document = await _admin.DocumentAsync(offer);

        await _admin.FailAsync(document, isFinal: false);
        Assert.Equal("preparing", await PdfAsync(offer));
        await _admin.FailAsync(document, isFinal: true);
        Assert.Equal("failed Why", await PdfAsync(offer));
    }

    [Fact]
    public async Task ALogoNeedsACompanyAndThePermission()
    {
        await using var delivery = await SalesPerson.StartAsync(database, "delivery");
        var company = await _anna.AddCompanyAsync();

        await _anna.Crm.AssertRefusedAsync("U1403", "call crm_internal.company_logo_set(uuidv7(), uuidv7())");
        await delivery.Crm.AssertRefusedAsync(
            "U1300",
            "call crm_internal.company_logo_set(@company, uuidv7())",
            new { company }
        );
        // Without a logo there is nothing to remove, and that is fine.
        await _anna.Crm.CallAsync("crm_app.company_logo_remove", new { company_id = company });
    }

    private async Task<Guid> AddLogoAsync(Guid company)
    {
        var key = Guid.CreateVersion7();
        await _anna.Crm.ExecuteAsync("call crm_internal.company_logo_set(@company, @key)", new { company, key });
        Assert.Equal(
            key,
            await _anna.Crm.OneAsync<Guid>(
                "select logo_key from crm_app.companies where id = @company",
                new { company }
            )
        );
        return key;
    }

    private Task<string> PdfAsync(Guid offer) =>
        _anna.Crm.OneAsync<string>(
            "select concat_ws(' ', pdf_status, pdf_error) from crm_app.offers where id = @offer",
            new { offer }
        );

    private Task<List<string>> TasksAsync(Guid subject) =>
        _admin.RowsAsync<string>(
            "select kind from jobs.tasks where subject_id = @subject order by id",
            new { subject }
        );
}
