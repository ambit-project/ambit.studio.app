namespace App.Files;

/// <summary>What a file is by its beginning. Its name and what the browser says about it may be anything.</summary>
public static class FileKind
{
    public const string Pdf = "application/pdf";

    /// <summary>
    /// The type of a PNG, a JPEG or a PDF, and null for anything else. Nothing is decoded. A PDF is a text at the beginning, so
    /// it says only what the file claims to be. Never show one as a page of our own address.
    /// </summary>
    public static string? Read(ReadOnlySpan<byte> file) =>
        file.StartsWith("%PDF-"u8) ? Pdf : PictureHeader.Read(file)?.ContentType;
}
