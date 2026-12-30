using System.Buffers.Binary;

namespace Studio.Gateway.Features.Profiles;

/// <summary>
/// A small square JPEG. The browser has already cut it out and made it smaller, so only the header is read here: a file of a
/// stranger is never decoded.
/// </summary>
internal static class AvatarPicture
{
    public const string ContentType = "image/jpeg";

    private const int Side = 256;
    private const int MaxBytes = 100 * 1024;

    private const byte Marker = 0xFF;
    private const byte StartOfImage = 0xD8;
    private const byte StartOfScan = 0xDA;

    /// <summary>The content decides, not what the browser says about it.</summary>
    public static bool IsGood(byte[] content) => content.Length <= MaxBytes && SizeOf(content) == (Side, Side);

    /// <summary>Goes from segment to segment up to the one with the size. Null when it is not a JPEG.</summary>
    private static (int Width, int Height)? SizeOf(ReadOnlySpan<byte> file)
    {
        if (file is not [Marker, StartOfImage, .. var rest])
        {
            return null;
        }
        while (rest is [Marker, var kind, _, _, ..] && kind != StartOfScan)
        {
            var length = BinaryPrimitives.ReadUInt16BigEndian(rest[2..]);
            // The length counts itself.
            if (length < 2 || rest.Length < length + 2)
            {
                return null;
            }
            var segment = rest.Slice(4, length - 2);
            if (IsFrame(kind))
            {
                // Precision, height, width.
                return segment.Length < 5
                    ? null
                    : (
                        BinaryPrimitives.ReadUInt16BigEndian(segment[3..]),
                        BinaryPrimitives.ReadUInt16BigEndian(segment[1..])
                    );
            }
            rest = rest[(length + 2)..];
        }
        return null;
    }

    /// <summary>C4, C8 and CC lie among them, but mean something else.</summary>
    private static bool IsFrame(byte kind) => kind is >= 0xC0 and <= 0xCF and not (0xC4 or 0xC8 or 0xCC);
}
