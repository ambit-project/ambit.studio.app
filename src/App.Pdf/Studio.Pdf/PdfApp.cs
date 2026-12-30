namespace Studio.Pdf;

/// <summary>A service of its own, so documents are drawn away from the database and from all passwords.</summary>
internal static class PdfApp
{
    /// <summary>A cover with a photograph has half a megabyte.</summary>
    private const int MaxDocumentBytes = 5 * 1024 * 1024;

    public static async Task RunAsync(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);
        builder.WebHost.ConfigureKestrel(server => server.Limits.MaxRequestBodySize = MaxDocumentBytes);
        builder
            .Services.AddOptions<FagusOptions>()
            .Bind(builder.Configuration)
            .ValidateDataAnnotations()
            .ValidateOnStart();
        builder.Services.AddSingleton<Fagus>();

        var app = builder.Build();
        PdfEndpoints.Map(app);
        await app.RunAsync();
    }
}
