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
    public async Task AWonLeadGivesDeliveryAClientForAProject()
    {
        var browser = await _system.SignInAsync(await _system.AddPersonAsync("sales", "delivery"));
        var name = $"Company {Guid.NewGuid()}";
        var company = await PostAsync("crm/company-create", new { name });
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

        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        while (await browser.StatusOfAsync($"/api/delivery/clients/{companyId}") == HttpStatusCode.NotFound)
        {
            await Task.Delay(100, limit.Token);
        }

        var project = await PostAsync("delivery/project-create", new { clientId = companyId, name = "Shop" });
        var saved = await GetAsync($"delivery/projects/{project.GetProperty("id").GetGuid()}");
        Assert.Equal(name, saved.GetProperty("clientName").GetString());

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
