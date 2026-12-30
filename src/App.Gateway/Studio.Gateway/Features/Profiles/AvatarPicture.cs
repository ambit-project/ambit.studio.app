using App.Files;

namespace Studio.Gateway.Features.Profiles;

/// <summary>A small square JPEG. The browser has already cut it out and made it smaller.</summary>
internal static class AvatarPicture
{
    public const string ContentType = PictureHeader.Jpeg;

    private const int Side = 256;
    private const int MaxBytes = 100 * 1024;

    private static readonly PictureHeader Good = new(ContentType, Side, Side);

    public static bool IsGood(byte[] content) => content.Length <= MaxBytes && PictureHeader.Read(content) == Good;
}
