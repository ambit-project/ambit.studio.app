namespace Studio.Gateway.Http;

internal static class WebPages
{
    extension(WebApplication app)
    {
        /// <summary>Otherwise an unknown address of the API would answer with the page, and to strangers too.</summary>
        public void MapUnknownApi() =>
            app.Map("/api/{**unknown}", () => TypedResults.NotFound()).RequireAuthorization().ExcludeFromDescription();

        /// <summary>
        /// The front end, built into wwwroot. Names of its files contain their hash, so a browser may keep them for good. The
        /// page itself is asked for each time.
        /// </summary>
        public void MapWebPages()
        {
            app.UseStaticFiles(
                new StaticFileOptions
                {
                    OnPrepareResponse = file =>
                        file.Context.Response.Headers.CacheControl = file.Context.Request.Path.StartsWithSegments(
                            "/assets"
                        )
                            ? "public, max-age=31536000, immutable"
                            : "no-cache",
                }
            );
            app.MapFallbackToFile(
                "index.html",
                new StaticFileOptions
                {
                    OnPrepareResponse = file => file.Context.Response.Headers.CacheControl = "no-cache",
                }
            );
        }
    }
}
