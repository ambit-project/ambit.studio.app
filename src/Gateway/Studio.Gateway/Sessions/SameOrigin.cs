using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Options;

namespace Studio.Gateway.Sessions;

internal sealed class OriginOptions
{
    /// <summary>Address of the pages that may send changes. Used only by a browser that does not say where it is.</summary>
    [ConfigurationKeyName("PUBLIC_ORIGIN")]
    [Required]
    // ReSharper disable once AutoPropertyCanBeMadeGetOnly.Global - filled from the configuration.
    public string PublicOrigin { get; init; } = "http://localhost:7510";
}

/// <summary>Lets in changes only from our own pages. SameSite alone would trust every subdomain of the site.</summary>
internal sealed class SameOrigin(RequestDelegate next, IOptions<OriginOptions> options)
{
    public Task InvokeAsync(HttpContext context) =>
        IsReading(context.Request.Method) || IsOurs(context.Request.Headers)
            ? next(context)
            : TypedResults
                .Problem(statusCode: StatusCodes.Status403Forbidden, detail: "This change came from another page.")
                .ExecuteAsync(context);

    private static bool IsReading(string method) =>
        HttpMethods.IsGet(method) || HttpMethods.IsHead(method) || HttpMethods.IsOptions(method);

    /// <summary>Browsers do not send Sec-Fetch-Site over plain HTTP, except to localhost.</summary>
    private bool IsOurs(IHeaderDictionary headers) =>
        headers.TryGetValue("Sec-Fetch-Site", out var site)
            ? site == "same-origin"
            : headers.Origin == options.Value.PublicOrigin;
}

internal static class SameOriginSetup
{
    extension(WebApplicationBuilder builder)
    {
        public void AddSameOrigin() =>
            builder
                .Services.AddOptions<OriginOptions>()
                .Bind(builder.Configuration)
                .ValidateDataAnnotations()
                .ValidateOnStart();
    }

    extension(WebApplication app)
    {
        public void UseSameOrigin() => app.UseMiddleware<SameOrigin>();
    }
}
