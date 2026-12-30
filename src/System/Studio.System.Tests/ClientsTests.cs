using System.Net;
using System.Text.Json;

namespace Studio.SystemTests;

/// <summary>From one service to the other, only through the gateway.</summary>
public sealed class ClientsTests(TestDatabase database) : IAsyncLifetime
{
    private readonly StudioSystem _system = new(database);

    public ValueTask InitializeAsync() => ValueTask.CompletedTask;

    public ValueTask DisposeAsync() => _system.DisposeAsync();

    [Fact]
    public async Task AWonLeadLeadsToSomethingToPayFor()
    {
        var browser = await _system.SignInAsync(await _system.AddPersonAsync("sales", "delivery", "accountant"));
        var name = $"Company {Guid.NewGuid()}";
        var company = await PostAsync("crm/company-create", new { name, address = "Oak Street 1" });
        var companyId = company.GetProperty("id").GetGuid();
        var lead = await PostAsync(
            "crm/lead-create",
            new
            {
                companyId,
                title = "Shop",
                estimatedValue = 1000,
            }
        );
        var id = lead.GetProperty("id").GetGuid();
        var version = (await GetAsync($"crm/leads/{id}")).GetProperty("rowVersion").GetInt64();
        await PostAsync("crm/lead-win", new { id, rowVersion = version });

        await UntilFoundAsync($"/api/delivery/clients/{companyId}");

        var project = await PostAsync("delivery/project-create", new { clientId = companyId, name = "Shop" });
        var saved = await GetAsync($"delivery/projects/{project.GetProperty("id").GetGuid()}");
        Assert.Equal(name, saved.GetProperty("clientName").GetString());

        var service = await PostAsync(
            "delivery/service-add",
            new
            {
                projectId = project.GetProperty("id").GetGuid(),
                kind = "cloud",
                name = "Hosting",
                netPrice = 30.5,
                billing = "monthly",
                renewsOn = "2028-05-01",
            }
        );
        var charge = (await GetAsync($"delivery/charges?serviceId={service.GetProperty("id").GetGuid()}")).GetProperty(
            "items"
        )[0];
        var found = $"billing/charges/{charge.GetProperty("id").GetGuid()}";
        await UntilFoundAsync($"/api/{found}");
        var payable = await GetAsync(found);
        Assert.Equal(name, payable.GetProperty("clientName").GetString());
        Assert.Equal(30.5m, payable.GetProperty("netPrice").GetDecimal());
        Assert.Equal("2028-04-01", payable.GetProperty("periodFrom").GetString());
        var client = await GetAsync($"billing/clients/{companyId}");
        Assert.Equal("Oak Street 1", client.GetProperty("address").GetString());

        async Task UntilFoundAsync(string address)
        {
            using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(20));
            while (await browser.StatusOfAsync(address) == HttpStatusCode.NotFound)
            {
                await Task.Delay(100, limit.Token);
            }
        }

        Task<JsonElement> GetAsync(string path) => ReadAsync(HttpMethod.Get, path, null);

        Task<JsonElement> PostAsync(string path, object body) => ReadAsync(HttpMethod.Post, path, body);

        async Task<JsonElement> ReadAsync(HttpMethod method, string path, object? body)
        {
            using var answer = await browser.SendAsync(method, $"/api/{path}", body);
            var text = await answer.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
            Assert.True(answer.IsSuccessStatusCode, $"{path}: {text}");
            return JsonElement.Parse(text);
        }
    }
}
