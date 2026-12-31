using Npgsql;

namespace Studio.Crm.Tests.Offers;

/// <summary>From the click to an offer that is sent. The worker is not here.</summary>
public sealed class OfferMailTests(TestDatabase database) : IAsyncLifetime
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
    public async Task AnOfferIsSentWhenTheMailServerHasTheMail()
    {
        var lead = await _anna.AddLeadAsync();
        var offer = await AddReadyOfferAsync(lead);

        await SendAsync(offer, SampleMail.With(" jan@client.example ", "Our\r\noffer"));

        var mail = await _admin.MailAsync(offer);
        Assert.Equal(
            "jan@client.example Our offer",
            await _admin.OneAsync<string>(
                "select recipient || ' ' || subject from crm.offer_mails where id = @mail",
                new { mail }
            )
        );
        Assert.Equal("sending 100.00", await _anna.OfferStateAsync(offer));
        Assert.Equal("new", await _anna.StageAsync(lead));
        // Until it is known whether the client has it, nothing else can be done.
        await _anna.AssertOfferRefusedAsync("U1957", null, "offer_send", offer, SampleMail.With());
        await _anna.AssertOfferRefusedAsync("U1957", null, "offer_reopen", offer);
        await _anna.AssertOfferRefusedAsync("U1957", null, "offer_mark_sent", offer);
        Assert.Equal(1, await CountAsync(offer));

        await _anna.Crm.AcceptedAsync(mail);
        Assert.Equal("sent 100.00", await _anna.OfferStateAsync(offer));
        await _anna.Crm.SentAsync(mail);
        // The same message again.
        await _anna.Crm.SentAsync(mail);

        Assert.Equal("sent 100.00", await _anna.OfferStateAsync(offer));
        Assert.Equal("offer", await _anna.StageAsync(lead));
        Assert.True(
            await _admin.OneAsync<bool>(
                "select o.sent_at = m.sent_at from crm.offers o, crm.offer_mails m where o.id = @offer and m.id = @mail",
                new { offer, mail }
            )
        );
        await _anna.OfferAsync("offer_win", offer);
    }

    [Fact]
    public async Task SendingNeedsThePdf()
    {
        var offer = await _anna.AddOfferAsync(await _anna.AddLeadAsync(), "approved");

        await _anna.AssertOfferRefusedAsync("U1956", null, "offer_send", offer, SampleMail.With());

        Assert.Equal(0, await CountAsync(offer));
    }

    [Theory]
    [InlineData("U1001", "recipient", " ", "Offer", "Hello")]
    [InlineData("U1062", "recipient", "jan", "Offer", "Hello")]
    [InlineData("U1062", "recipient", "jan@client.example, ewa@client.example", "Offer", "Hello")]
    [InlineData("U1001", "subject", "jan@client.example", " ", "Hello")]
    [InlineData("U1001", "body", "jan@client.example", "Offer", " ")]
    public async Task AMailNeedsAllItsParts(string code, string column, string recipient, string subject, string body)
    {
        var offer = await AddReadyOfferAsync(await _anna.AddLeadAsync());

        await _anna.AssertOfferRefusedAsync(
            code,
            column,
            "offer_send",
            offer,
            SampleMail.With(recipient, subject, body)
        );

        Assert.Equal("approved 100.00", await _anna.OfferStateAsync(offer));
        Assert.Equal(0, await CountAsync(offer));
    }

    /// <summary>Two windows, or a colleague. The second one waits for the first, and then the mail is already ordered.</summary>
    [Fact]
    public async Task TwoClicksAtOnceOrderOneMail()
    {
        var token = TestContext.Current.CancellationToken;
        await using var ewa = await SalesPerson.StartAsync(database, "sales_manager");
        var offer = await AddReadyOfferAsync(await _anna.AddLeadAsync());

        await using var transaction = await _anna.Crm.BeginTransactionAsync(token);
        await SendAsync(offer);
        var waiting = ewa.AssertOfferRefusedAsync("U1957", null, "offer_send", offer, SampleMail.With());
        await database.WaitUntilBlockedAsync(ewa.Crm);
        await transaction.CommitAsync(token);
        await waiting;

        Assert.Equal(1, await CountAsync(offer));
    }

    [Fact]
    public async Task AMailThatWasGivenUpCanBeSentAgain()
    {
        var offer = await AddReadyOfferAsync(await _anna.AddLeadAsync());
        await SendAsync(offer);
        var first = await _admin.MailAsync(offer);

        await _admin.FailAsync(first, isFinal: false);
        Assert.Equal("sending 100.00", await _anna.OfferStateAsync(offer));
        await _admin.FailAsync(first, isFinal: true);
        Assert.Equal("approved 100.00", await _anna.OfferStateAsync(offer));
        Assert.Equal(
            "jan@client.example Why",
            await _anna.Crm.OneAsync<string>(
                "select mail_recipient || ' ' || mail_error from crm_app.offers where id = @offer",
                new { offer }
            )
        );

        await SendAsync(offer, SampleMail.With("ewa@client.example"));
        Assert.Equal("sending 100.00", await _anna.OfferStateAsync(offer));
        var second = await _admin.MailAsync(offer);
        await _anna.Crm.AcceptedAsync(second);
        // Somebody lets the worker try the first one again.
        Assert.Empty(await ReadAsync(first));
        Assert.Equal([true], await ReadAsync(second));
    }

    [Theory]
    [InlineData("offer_mark_sent")]
    [InlineData("offer_reopen")]
    public async Task AMailThatWasGivenUpIsForgottenWithTheNextStep(string step)
    {
        var offer = await AddReadyOfferAsync(await _anna.AddLeadAsync());
        await SendAsync(offer);
        var mail = await _admin.MailAsync(offer);
        await _admin.FailAsync(mail, isFinal: true);

        await _anna.OfferAsync(step, offer);

        Assert.Empty(await ReadAsync(mail));
        Assert.Equal(
            "",
            await _anna.Crm.OneAsync<string>(
                "select coalesce(mail_error, '') from crm_app.offers where id = @offer",
                new { offer }
            )
        );
    }

    /// <summary>Winning another offer closes the lead, so the client must not get this one.</summary>
    [Fact]
    public async Task ClosingTheLeadStopsAMailThatHasNotGone()
    {
        var lead = await _anna.AddLeadAsync();
        var won = await _anna.AddOfferAsync(lead, "sent");
        var offer = await AddReadyOfferAsync(lead);
        await SendAsync(offer);
        var mail = await _admin.MailAsync(offer);
        Assert.Equal("", await ObstacleAsync());

        await _anna.OfferAsync("offer_win", won);

        Assert.Equal("lead_closed", await ObstacleAsync());

        Task<string> ObstacleAsync() =>
            _anna.Crm.OneAsync<string>(
                "select coalesce(obstacle, '') from crm_internal.offer_mail_read(@mail)",
                new { mail }
            );
    }

    /// <summary>The mail has gone, so it has to be known, also when the one who clicked does not see the lead any more.</summary>
    [Fact]
    public async Task AnotherOwnerInTheMeantimeGetsAnOfferThatIsSent()
    {
        await using var ewa = await SalesPerson.StartAsync(database, "sales_manager");
        await using var piotr = await SalesPerson.StartAsync(database);
        var lead = await _anna.AddLeadAsync();
        var offer = await AddReadyOfferAsync(lead);
        await SendAsync(offer);
        var mail = await _admin.MailAsync(offer);
        await ewa.Crm.ChangeAsync(
            "crm_app.lead_assign",
            new
            {
                id = lead,
                owner_id = piotr.Id,
                row_version = await ewa.VersionAsync("leads", lead),
            }
        );

        await _anna.Crm.AcceptedAsync(mail);
        await _anna.Crm.SentAsync(mail);

        Assert.Equal("sent 100.00", await piotr.OfferStateAsync(offer));
        await piotr.AssertOfferRefusedAsync("U1951", null, "offer_reopen", offer);
        await piotr.AssertOfferRefusedAsync("U1951", null, "offer_send", offer, SampleMail.With());
        await piotr.OfferAsync("offer_win", offer);
        Assert.Equal("won 100.00", await piotr.OfferStateAsync(offer));
        Assert.Equal("won", await piotr.StageAsync(lead));
    }

    private async Task<Guid> AddReadyOfferAsync(Guid lead)
    {
        var offer = await _anna.AddOfferAsync(lead, "approved");
        await _anna.Crm.DrawnAsync(await _admin.DocumentAsync(offer));
        return offer;
    }

    private Task SendAsync(Guid offer, Dictionary<string, object?>? mail = null) =>
        _anna.OfferAsync("offer_send", offer, mail ?? SampleMail.With());

    /// <summary>What the worker gets: nothing, or whether it has already gone.</summary>
    private Task<List<bool>> ReadAsync(Guid mail) =>
        _anna.Crm.RowsAsync<bool>("select is_sent from crm_internal.offer_mail_read(@mail)", new { mail });

    /// <summary>Mails that were ordered, each with its task.</summary>
    private Task<long> CountAsync(Guid offer) =>
        _admin.OneAsync<long>(
            """
            select count(*) from crm.offer_mails m join crm.offer_documents d on d.id = m.document_id
            join jobs.tasks t on t.subject_id = m.id and t.kind = 'offer_mail' where d.offer_id = @offer
            """,
            new { offer }
        );
}
