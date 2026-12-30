using System.Buffers.Binary;

namespace App.Files;

/// <summary>What the beginning of a picture says about it.</summary>
public sealed record PictureHeader(string ContentType, int Width, int Height)
{
    public const string Jpeg = "image/jpeg";
    public const string Png = "image/png";

    private const byte Marker = 0xFF;
    private const byte StartOfImage = 0xD8;
    private const byte StartOfScan = 0xDA;

    private static ReadOnlySpan<byte> PngSignature => [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    /// <summary>
    /// The content decides, not its name. A file of a stranger is never decoded, only its header is read. Null when it is
    /// neither a JPEG nor a PNG.
    /// </summary>
    public static PictureHeader? Read(ReadOnlySpan<byte> file) =>
        file.StartsWith(PngSignature) ? ReadPng(file[PngSignature.Length..]) : ReadJpeg(file);

    /// <summary>The first chunk has the size: its length, its name, width, height.</summary>
    private static PictureHeader? ReadPng(ReadOnlySpan<byte> rest)
    {
        if (rest.Length < 16 || !rest[4..8].SequenceEqual("IHDR"u8))
        {
            return null;
        }
        var (width, height) = (
            BinaryPrimitives.ReadInt32BigEndian(rest[8..]),
            BinaryPrimitives.ReadInt32BigEndian(rest[12..])
        );
        return width > 0 && height > 0 ? new PictureHeader(Png, width, height) : null;
    }

    /// <summary>Goes from segment to segment up to the one with the size.</summary>
    private static PictureHeader? ReadJpeg(ReadOnlySpan<byte> file)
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
                    : new PictureHeader(
                        Jpeg,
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
