using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Configuration;

namespace App.Files;

// ReSharper disable AutoPropertyCanBeMadeGetOnly.Global - filled from the configuration.

public sealed class FileStoreOptions
{
    /// <summary>Of the storage, for example http://127.0.0.1:9000.</summary>
    [ConfigurationKeyName("FILES_URL")]
    [Required, Url]
    public string Url { get; init; } = "";

    [ConfigurationKeyName("FILES_BUCKET")]
    [Required]
    public string Bucket { get; init; } = "";

    [ConfigurationKeyName("FILES_ACCESS_KEY")]
    [Required]
    public string AccessKey { get; init; } = "";

    [ConfigurationKeyName("FILES_SECRET_KEY")]
    [Required]
    public string SecretKey { get; init; } = "";
}
