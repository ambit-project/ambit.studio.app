using System.ComponentModel.DataAnnotations;

namespace Studio.Mcp.Services;

internal sealed class ServicesOptions
{
    [ConfigurationKeyName("CRM_URL")]
    [Required, Url]
    // ReSharper disable once AutoPropertyCanBeMadeGetOnly.Global - filled from the configuration.
    public string Crm { get; init; } = "http://127.0.0.1:7513";

    [ConfigurationKeyName("DELIVERY_URL")]
    [Required, Url]
    // ReSharper disable once AutoPropertyCanBeMadeGetOnly.Global - filled from the configuration.
    public string Delivery { get; init; } = "http://127.0.0.1:7514";

    [ConfigurationKeyName("BILLING_URL")]
    [Required, Url]
    // ReSharper disable once AutoPropertyCanBeMadeGetOnly.Global - filled from the configuration.
    public string Billing { get; init; } = "http://127.0.0.1:7517";
}

/// <summary>A part of the API with a description of its own.</summary>
/// <param name="Permission">
/// It only decides what is on the list of tools. The service asks for it again, and the database for the rest.
/// </param>
internal sealed record ServiceModule(string Name, string Address, string Permission)
{
    public static IReadOnlyList<ServiceModule> AllOf(ServicesOptions services) =>
        [
            new("crm", services.Crm, "crm.view"),
            new("presales", services.Crm, "prospects.view"),
            new("delivery", services.Delivery, "delivery.view"),
            new("billing", services.Billing, "billing.view"),
        ];
}
