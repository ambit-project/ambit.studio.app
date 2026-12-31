using System.Text.Json.Nodes;
using Studio.Shared.Sessions;

namespace Studio.Mcp.Services;

/// <summary>What a service has answered. The text is empty when it had nothing to say.</summary>
internal sealed record ServiceAnswer(int Status, string Text)
{
    public bool IsSuccess => Status is >= 200 and < 300;
}

/// <summary>Asks the services on behalf of whoever asks here, with the same hash of the key.</summary>
internal sealed class ServiceClient(IHttpClientFactory clients, IHttpContextAccessor accessor)
{
    public const string Name = "services";

    /// <summary>The same for everybody, so it needs nobody.</summary>
    public async Task<string> DescribeAsync(ServiceModule module, CancellationToken cancellationToken)
    {
        using var client = clients.CreateClient(Name);
        return await client.GetStringAsync(
            new Uri(new Uri(module.Address), $"/openapi/{module.Name}.json"),
            cancellationToken
        );
    }

    public Task<ServiceAnswer> ReadAsync(
        string address,
        string path,
        QueryString query,
        CancellationToken cancellationToken
    ) => SendAsync(new HttpRequestMessage(HttpMethod.Get, new Uri(new Uri(address), path + query)), cancellationToken);

    public Task<ServiceAnswer> ChangeAsync(
        string address,
        string path,
        JsonObject body,
        CancellationToken cancellationToken
    ) =>
        SendAsync(
            new HttpRequestMessage(HttpMethod.Post, new Uri(new Uri(address), path))
            {
                Content = JsonContent.Create(body),
            },
            cancellationToken
        );

    private async Task<ServiceAnswer> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        using (request)
        {
            request.Headers.Add(
                SessionHeader.Name,
                SessionHeader.Format(SessionHeader.Read(accessor.HttpContext!.Request)!)
            );
            using var client = clients.CreateClient(Name);
            using var answer = await client.SendAsync(request, cancellationToken);
            return new ServiceAnswer((int)answer.StatusCode, await answer.Content.ReadAsStringAsync(cancellationToken));
        }
    }
}

internal static class ServiceClientSetup
{
    extension(WebApplicationBuilder builder)
    {
        public void AddServiceClient()
        {
            builder
                .Services.AddOptions<ServicesOptions>()
                .Bind(builder.Configuration)
                .ValidateDataAnnotations()
                .ValidateOnStart();
            builder.Services.AddHttpContextAccessor();
            builder.Services.AddSingleton<ServiceClient>();
            builder
                .Services.AddHttpClient(ServiceClient.Name, client => client.Timeout = TimeSpan.FromSeconds(30))
                // A service never sends anybody elsewhere, and the hash must not go there.
                .ConfigurePrimaryHttpMessageHandler(() =>
                    new SocketsHttpHandler
                    {
                        AllowAutoRedirect = false,
                        UseCookies = false,
                        UseProxy = false,
                    }
                );
        }
    }
}
