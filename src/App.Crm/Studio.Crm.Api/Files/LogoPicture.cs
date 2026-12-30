using App.Files;

namespace Studio.Crm.Api.Files;

/// <summary>PNG or JPEG. The browser has already made it smaller. No SVG, because it may have a script in it.</summary>
internal static class LogoPicture
{
    public const string Rule = "This is not a PNG or a JPEG of at most 800 × 400 pixels and 200 kB.";

    private const int MaxWidth = 800;
    private const int MaxHeight = 400;
    private const int MaxBytes = 200 * 1024;

    /// <summary>Null when it is something else.</summary>
    public static StoredFile? Check(byte[] content) =>
        content.Length <= MaxBytes && PictureHeader.Read(content) is { Width: <= MaxWidth, Height: <= MaxHeight } header
            ? new StoredFile(content, header.ContentType)
            : null;
}
