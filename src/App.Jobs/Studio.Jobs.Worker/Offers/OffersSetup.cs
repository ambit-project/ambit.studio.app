using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Options;
using Studio.Jobs.Worker.Tasks;

namespace Studio.Jobs.Worker.Offers;

// ReSharper disable once ClassNeverInstantiated.Global - made from the configuration.
internal sealed class PdfOptions
{
    /// <summary>Of the service that draws, for example http://pdf:8080.</summary>
    [ConfigurationKeyName("PDF_URL")]
    [Required, Url]
    // ReSharper disable once AutoPropertyCanBeMadeGetOnly.Global - filled from the configuration.
    public string Url { get; init; } = "";
}

internal static class OffersSetup
{
    extension(WebApplicationBuilder builder)
    {
        public void AddOffers()
        {
            builder
                .Services.AddOptions<PdfOptions>()
                .Bind(builder.Configuration)
                .ValidateDataAnnotations()
                .ValidateOnStart();
            builder.Services.AddHttpClient(PdfClient.Name, (services, http) =>
            {
                http.BaseAddress = new Uri(services.GetRequiredService<IOptions<PdfOptions>>().Value.Url);
                // Longer than the service lets one document take.
                http.Timeout = TimeSpan.FromSeconds(40);
            });
            builder.Services.AddSingleton<PdfClient>();
            builder.Services.AddSingleton<OfferDocuments>();
            builder.Services.AddSingleton<OfferTemplate>();
            builder.Services.AddSingleton<OfferMails>();
            builder.Services.AddSingleton<ITaskHandler, DrawOffer>();
            builder.Services.AddSingleton<ITaskHandler, SendOffer>();
            builder.Services.AddSingleton<ITaskHandler>(services => new DeleteFile(
                "offer_file_delete",
                FilePaths.Offer,
                services
            ));
            builder.Services.AddSingleton<ITaskHandler>(services => new DeleteFile(
                "company_logo_delete",
                FilePaths.Logo,
                services
            ));
            builder.Services.AddSingleton<ITaskHandler>(services => new DeleteFile(
                "marketing_file_delete",
                FilePaths.Marketing,
                services
            ));
        }
    }
}
