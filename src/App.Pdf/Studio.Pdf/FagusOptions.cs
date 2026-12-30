using System.ComponentModel.DataAnnotations;

namespace Studio.Pdf;

// ReSharper disable once ClassNeverInstantiated.Global - made from the configuration.
internal sealed class FagusOptions
{
    /// <summary>Where the program is. The image has it here.</summary>
    [ConfigurationKeyName("FAGUS_PATH")]
    [Required]
    // ReSharper disable once AutoPropertyCanBeMadeGetOnly.Global - filled from the configuration.
    public string Path { get; init; } = "/usr/local/bin/fagus";
}
