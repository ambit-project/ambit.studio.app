namespace Studio.Gateway.Tests.Support;

/// <summary>Files that look like a JPEG as far as the header goes, which is all that the gateway reads.</summary>
internal static class Pictures
{
    public static byte[] Jpeg(int width = 256, int height = 256, int bytes = 200, byte frame = 0xC0)
    {
        byte[] header =
        [
            0xFF,
            0xD8,
            // A segment before the size, as browsers write it.
            0xFF,
            0xE0,
            0,
            4,
            1,
            1,
            // The size, with one component.
            0xFF,
            frame,
            0,
            11,
            8,
            (byte)(height >> 8),
            (byte)height,
            (byte)(width >> 8),
            (byte)width,
            1,
            1,
            0x11,
            0,
        ];
        return [.. header, .. new byte[bytes - header.Length]];
    }
}
