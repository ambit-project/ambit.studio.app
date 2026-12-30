namespace Studio.Gateway.Http;

internal static class SecurityHeaders
{
    /// <summary>Styles inside elements are needed by components that measure themselves, like menus.</summary>
    private const string OnlyOurOwn =
        "default-src 'self'; style-src 'self' 'unsafe-inline'; img-src 'self' data:; object-src 'none'; "
        + "base-uri 'self'; form-action 'self'; frame-ancestors 'none'";

    extension(IApplicationBuilder app)
    {
        public void UseSecurityHeaders() =>
            app.Use(
                (context, next) =>
                {
                    // At the last moment, because an error clears the headers set before it.
                    context.Response.OnStarting(
                        static state =>
                        {
                            var context = (HttpContext)state;
                            var headers = context.Response.Headers;
                            headers.ContentSecurityPolicy = OnlyOurOwn;
                            headers.XContentTypeOptions = "nosniff";
                            headers["Referrer-Policy"] = "same-origin";
                            if (context.Request.Path.StartsWithSegments("/api"))
                            {
                                headers.CacheControl = "no-store";
                            }
                            return Task.CompletedTask;
                        },
                        context
                    );
                    return next(context);
                }
            );
    }
}
