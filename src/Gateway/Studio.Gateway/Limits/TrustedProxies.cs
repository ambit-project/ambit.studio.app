using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Options;

namespace Studio.Gateway.Limits;

/// <summary>
/// Behind another proxy the address of the browser comes in a header. Anybody could write anything there, so it counts only
/// from these networks.
/// </summary>
internal sealed class TrustedProxiesOptions
{
    /// <summary>Separated by commas. Nobody when empty.</summary>
    [ConfigurationKeyName("TRUSTED_PROXIES")]
    // ReSharper disable once MemberCanBePrivate.Global, AutoPropertyCanBeMadeGetOnly.Global - filled from the configuration.
    public string Networks { get; init; } = "";

    private string[] Parts =>
        Networks.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);

    public bool AreNetworks() => Parts.All(part => System.Net.IPNetwork.TryParse(part, out _));

    public IReadOnlyList<System.Net.IPNetwork> Parse() => [.. Parts.Select(System.Net.IPNetwork.Parse)];
}

internal static class TrustedProxiesSetup
{
    extension(WebApplicationBuilder builder)
    {
        public void AddTrustedProxies()
        {
            builder
                .Services.AddOptions<TrustedProxiesOptions>()
                .Bind(builder.Configuration)
                .Validate(
                    options => options.AreNetworks(),
                    "TRUSTED_PROXIES is not a list of networks like 10.0.0.0/24, separated by commas."
                )
                .ValidateOnStart();
            builder
                .Services.AddOptions<ForwardedHeadersOptions>()
                .Configure<IOptions<TrustedProxiesOptions>>(
                    (forwarded, trusted) =>
                    {
                        var networks = trusted.Value.Parse();
                        // With no networks at all the framework would believe everybody.
                        forwarded.ForwardedHeaders =
                            networks.Count > 0 ? ForwardedHeaders.XForwardedFor : ForwardedHeaders.None;
                        forwarded.KnownProxies.Clear();
                        forwarded.KnownIPNetworks.Clear();
                        foreach (var network in networks)
                        {
                            forwarded.KnownIPNetworks.Add(network);
                        }
                    }
                );
        }
    }
}
