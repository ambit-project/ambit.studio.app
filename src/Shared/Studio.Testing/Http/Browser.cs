using System.Net;

namespace Studio.Testing.Http;

/// <summary>Remembers the session cookie and says, like a browser on our page, where a change comes from.</summary>
public sealed class Browser(HttpClient client)
{
    private const string Cookie = "__Host-studio.session";

    public string? Token { get; private set; }

    public Task<HttpResponseMessage> SendAsync(
        HttpMethod method,
        string path,
        object? body = null,
        params (string Name, string? Value)[] headers
    ) => SendContentAsync(method, path, body is null ? null : JsonContent.Create(body), headers);

    public async Task<HttpResponseMessage> SendContentAsync(
        HttpMethod method,
        string path,
        HttpContent? content,
        params (string Name, string? Value)[] headers
    )
    {
        using var request = new HttpRequestMessage(method, path);
        request.Content = content;
        request.Headers.Add("Sec-Fetch-Site", "same-origin");
        if (Token is not null)
        {
            request.Headers.Add("Cookie", $"{Cookie}={Token}");
        }
        foreach (var (name, value) in headers)
        {
            request.Headers.Remove(name);
            if (value is not null)
            {
                request.Headers.Add(name, value);
            }
        }
        var answer = await client.SendAsync(request, TestContext.Current.CancellationToken);
        if (answer.Headers.TryGetValues("Set-Cookie", out var cookies))
        {
            var value = cookies.Single().Split(';')[0][(Cookie.Length + 1)..];
            Token = value == "" ? null : value;
        }
        return answer;
    }

    /// <summary>With another token, as if the cookie was kept from before.</summary>
    public Browser WithToken(string? token) => new(client) { Token = token };

    public async Task<HttpStatusCode> StatusOfAsync(string path)
    {
        using var answer = await SendAsync(HttpMethod.Get, path);
        return answer.StatusCode;
    }
}
