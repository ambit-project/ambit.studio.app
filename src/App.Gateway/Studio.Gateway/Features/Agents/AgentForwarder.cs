using Microsoft.Extensions.Options;
using Microsoft.Net.Http.Headers;
using Studio.Gateway.Features.ApiKeys;
using Studio.Gateway.Proxy;
using Studio.Shared.Sessions;
using Yarp.ReverseProxy.Configuration;
using Yarp.ReverseProxy.Forwarder;

namespace Studio.Gateway.Features.Agents;

/// <summary>Passes a request on to the service for agents, with the hash of the key in place of the key.</summary>
internal sealed class AgentForwarder(
    IHttpForwarder forwarder,
    IForwarderHttpClientFactory clients,
    IOptions<ServicesOptions> services
) : IDisposable
{
    private readonly HttpMessageInvoker _client = clients.CreateClient(
        new ForwarderHttpClientContext { NewConfig = HttpClientConfig.Empty }
    );

    public async Task SendAsync(HttpContext context, byte[] keyHash) =>
        await forwarder.SendAsync(
            context,
            services.Value.Mcp,
            _client,
            ForwarderRequestConfig.Empty,
            new WithHash(keyHash)
        );

    public void Dispose() => _client.Dispose();

    private sealed class WithHash(byte[] keyHash) : HttpTransformer
    {
        public override async ValueTask TransformRequestAsync(
            HttpContext httpContext,
            HttpRequestMessage proxyRequest,
            string destinationPrefix,
            CancellationToken cancellationToken
        )
        {
            await base.TransformRequestAsync(httpContext, proxyRequest, destinationPrefix, cancellationToken);
            proxyRequest.Headers.Host = null;
            proxyRequest.Headers.Remove(HeaderNames.Authorization);
            proxyRequest.Headers.Remove(HeaderNames.Cookie);
            proxyRequest.Headers.Remove(ApiKey.Header);
            // One sent from outside would be believed.
            proxyRequest.Headers.Remove(SessionHeader.Name);
            proxyRequest.Headers.Add(SessionHeader.Name, SessionHeader.Format(keyHash));
        }
    }
}
