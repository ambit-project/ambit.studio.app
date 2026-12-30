using System.Net;
using Microsoft.Net.Http.Headers;

namespace Studio.Gateway.Sessions;

/// <summary>Where somebody signs in from. The browser says about itself what it wants, so it is only a hint.</summary>
internal sealed record BrowserOrigin(IPAddress? Address, string? Browser)
{
    public static BrowserOrigin Of(HttpContext context)
    {
        var address = context.Connection.RemoteIpAddress;
        var browser = context.Request.Headers[HeaderNames.UserAgent].ToString();
        return new(
            // An address of version 4 may come inside one of version 6.
            address is { IsIPv4MappedToIPv6: true }
                ? address.MapToIPv4()
                : address,
            browser == "" ? null : browser
        );
    }
}
