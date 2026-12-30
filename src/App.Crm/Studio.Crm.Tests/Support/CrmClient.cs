using System.Text.Json;
using Studio.Shared.Sessions;

namespace Studio.Crm.Tests.Support;

/// <summary>Somebody who asks the service, with the header that the gateway adds.</summary>
internal sealed class CrmClient(HttpClient client, Person person) : IDisposable
{
    public static async Task<CrmClient> StartAsync(Service service, TestDatabase database, string role = "sales") =>
        new(service.CreateClient(), await database.AddPersonAsync([role]));

    public Task<(int Status, JsonElement Body)> GetAsync(string path) => SendAsync(HttpMethod.Get, path, null);

    public Task<(int Status, JsonElement Body)> PostAsync(string path, object body) =>
        SendAsync(HttpMethod.Post, path, body);

    public void Dispose() => client.Dispose();

    private async Task<(int, JsonElement)> SendAsync(HttpMethod method, string path, object? body)
    {
        using var request = new HttpRequestMessage(method, $"/api/crm/{path}");
        request.Headers.Add(SessionHeader.Name, SessionHeader.Format(person.TokenHash));
        request.Content = body is null ? null : JsonContent.Create(body);
        using var answer = await client.SendAsync(request, TestContext.Current.CancellationToken);
        var text = await answer.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        return ((int)answer.StatusCode, text == "" ? default : JsonElement.Parse(text));
    }
}
