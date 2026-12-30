namespace Studio.Billing.Tests.Api;

[Collection("billing")]
public sealed class BillingApiTests(TestDatabase database) : IAsyncLifetime
{
    private readonly Service _service = Service.Start<Program>(database);

    public ValueTask InitializeAsync() => ValueTask.CompletedTask;

    public ValueTask DisposeAsync() => _service.DisposeAsync();

    [Fact]
    public Task TheDescriptionOfBillingIsUpToDate() => ApiDescription.AssertUpToDateAsync(_service, "billing");

    [Fact]
    public async Task EverythingThatCanBeReadAnswers()
    {
        using var accountant = await ServiceClient.StartAsync(_service, "billing", database, "accountant");
        await accountant.AssertEverythingAnswersAsync(
            16,
            ("client-statement", $"?clientId={Guid.CreateVersion7()}&currencyCode=PLN"),
            ("payment-preview", $"?clientId={Guid.CreateVersion7()}&currencyCode=PLN&amount=10.5")
        );
    }

    /// <summary>The numbers and versions go through JSON here, unlike in the tests of the rules.</summary>
    [Fact]
    public async Task FromAChargeToAPayment()
    {
        await using var data = await Accountant.StartAsync(database);
        var client = await data.AddClientAsync();
        await data.AddChargeAsync(client, 100.5m);
        using var ola = await ServiceClient.StartAsync(_service, "billing", database, "accountant");

        Assert.Equal(200, (await ola.PostAsync("drafts-prepare", new { clientId = client })).Status);
        var draft = await FirstAsync("");
        var issued = await ola.PostAsync(
            "invoice-issue",
            new { id = draft.GetProperty("id"), rowVersion = draft.GetProperty("rowVersion") }
        );
        Assert.True(issued.Status == 200, issued.Body.ToString());
        Assert.StartsWith("FV/", issued.Body.GetProperty("number").GetString(), StringComparison.Ordinal);
        await ola.CreateAsync(
            "payment-add",
            new
            {
                clientId = client,
                receivedOn = await data.TodayAsync(),
                amount = 123.62m,
                currencyCode = "PLN",
            }
        );

        var invoice = await FirstAsync("&status=settled");
        Assert.Equal(123.62m, invoice.GetProperty("paid").GetDecimal());
        Assert.Equal(
            (409, "U1931"),
            ServiceClient.Refusal(
                await ola.PostAsync("draft-delete", new { id = invoice.GetProperty("id"), rowVersion = 1 })
            )
        );

        async Task<System.Text.Json.JsonElement> FirstAsync(string filter)
        {
            var (status, body) = await ola.GetAsync($"invoices?clientId={client}{filter}");
            Assert.True(status == 200, body.ToString());
            return body.GetProperty("items")[0];
        }
    }

    [Theory]
    [InlineData("accountant", 200)]
    [InlineData("sales_manager", 200)]
    [InlineData("sales", 403)]
    [InlineData("delivery", 403)]
    [InlineData("admin", 403)]
    public async Task OnlySomeRolesSeeIt(string role, int status)
    {
        using var client = await ServiceClient.StartAsync(_service, "billing", database, role);
        Assert.Equal(status, (await client.GetAsync("charges")).Status);
    }
}
