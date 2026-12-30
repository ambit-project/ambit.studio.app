using Studio.Shared.Sessions;

namespace Studio.Gateway.Sessions;

internal static class SessionCookie
{
    /// <summary>With this prefix a browser refuses a cookie set by a subdomain or without HTTPS.</summary>
    private const string Name = "__Host-studio.session";

    /// <summary>Null without a cookie, and for anything that could not have been issued.</summary>
    public static byte[]? ReadTokenHash(HttpRequest request) =>
        request.Cookies[Name] is { } token && SessionToken.IsWellFormed(token) ? SessionToken.Hash(token) : null;

    /// <summary>Without an age, so the browser forgets it when closed.</summary>
    public static void Write(HttpResponse response, string token) => response.Cookies.Append(Name, token, Options());

    public static void Remove(HttpResponse response) => response.Cookies.Delete(Name, Options());

    private static CookieOptions Options() =>
        new()
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Lax,
            Path = "/",
        };
}

internal static class BrowserSessionsSetup
{
    extension(WebApplicationBuilder builder)
    {
        /// <summary>The gateway knows a session by its cookie, and only the gateway prolongs it.</summary>
        public void AddBrowserSessions() =>
            builder.AddSessions(options =>
            {
                options.ReadTokenHash = SessionCookie.ReadTokenHash;
                options.Prolong = true;
            });
    }
}
