namespace Studio.Billing.Tests.Invoices;

[Collection("billing")]
public sealed class InvoicesListTests(TestDatabase database)
{
    [Fact]
    public async Task TheListAndItsCountFindTheSame()
    {
        await using var ola = await Accountant.StartAsync(database);
        var client = await ola.AddClientAsync();
        var name = $"100% {client}";
        await ola.ChangeClientAsync(client, 2, name);
        var number = await ola.IssueAsync(await ola.AddDraftAsync(client, 10m));
        await ola.AddDraftAsync(client, 20m);

        Assert.Equal(2, await CountAsync("p_q => @name", new { name }));
        Assert.Equal(1, await CountAsync("p_q => @number", new { number = number.ToLowerInvariant() }));
        Assert.Equal(
            1,
            await CountAsync("p_client_id => @client, p_status => 'draft', p_kind => 'invoice'", new { client })
        );
        Assert.Equal(0, await CountAsync("p_client_id => @client, p_kind => 'correction'", new { client }));
        // A percent sign is a character here and not any text.
        Assert.Equal(0, await CountAsync("p_q => @phrase", new { phrase = $"1%{client}" }));

        Task<long> CountAsync(string filter, object? arguments = null) =>
            ola.Billing.OneAsync<long>($"select total from billing_app.invoices_count({filter})", arguments);
    }
}
