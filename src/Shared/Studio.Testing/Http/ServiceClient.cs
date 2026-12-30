using System.Text.Json;
using Studio.Shared.Sessions;
using Studio.Testing.Database;
using Studio.Testing.People;

namespace Studio.Testing.Http;

/// <summary>Somebody who asks the service, with the header that the gateway adds.</summary>
public sealed class ServiceClient(HttpClient client, string service, Person person) : IDisposable
{
    public static async Task<ServiceClient> StartAsync(
        Service service,
        string name,
        TestDatabase database,
        string role
    ) => new(service.CreateClient(), name, await database.AddPersonAsync([role]));

    public Task<(int Status, JsonElement Body)> GetAsync(string path) => SendAsync(HttpMethod.Get, path, null);

    public Task<(int Status, JsonElement Body)> PostAsync(string path, object body) =>
        SendAsync(HttpMethod.Post, path, body);

    public void Dispose() => client.Dispose();

    /// <summary>The id of what was added.</summary>
    public async Task<Guid> CreateAsync(string procedure, object body)
    {
        var (status, answer) = await PostAsync(procedure, body);
        Assert.True(status == 200, answer.ToString());
        return answer.GetProperty("id").GetGuid();
    }

    /// <summary>Every address with GET answers, so each view and function works through the API.</summary>
    public async Task AssertEverythingAnswersAsync(int atLeast, params (string Path, string Query)[] needed)
    {
        var document = JsonElement.Parse(
            await client.GetStringAsync($"/openapi/{service}.json", TestContext.Current.CancellationToken)
        );
        var prefix = $"/api/{service}/";
        var paths = document
            .GetProperty("paths")
            .EnumerateObject()
            .Where(path =>
                path.Value.TryGetProperty("get", out _) && !path.Name.Contains('{', StringComparison.Ordinal)
            )
            .Select(path => path.Name[prefix.Length..])
            .ToList();
        Assert.True(paths.Count >= atLeast, $"Only {paths.Count}");

        foreach (var path in paths)
        {
            var query = needed.FirstOrDefault(pair => pair.Path == path).Query;
            var (status, body) = await GetAsync(path + query);
            Assert.True(status == 200, $"{path}: {status} {body}");
        }
    }

    /// <summary>For an answer that is not JSON.</summary>
    public async Task<HttpResponseMessage> SendRawAsync(HttpMethod method, string path, object? body = null)
    {
        using var request = new HttpRequestMessage(method, $"/api/{service}/{path}");
        request.Headers.Add(SessionHeader.Name, SessionHeader.Format(person.TokenHash));
        request.Content = body is null ? null : JsonContent.Create(body);
        return await client.SendAsync(request, TestContext.Current.CancellationToken);
    }

    public static (int, string?) Refusal((int Status, JsonElement Body) answer) =>
        (answer.Status, answer.Body.GetProperty("dbError").GetString());

    private async Task<(int, JsonElement)> SendAsync(HttpMethod method, string path, object? body)
    {
        using var answer = await SendRawAsync(method, path, body);
        var text = await answer.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        return ((int)answer.StatusCode, text == "" ? default : JsonElement.Parse(text));
    }
}
