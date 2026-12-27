using System.Buffers.Binary;

namespace FashionStore.Web.Services;

public static class ImageUpload
{
    public static string? Extension(byte[] bytes)
    {
        ReadOnlySpan<byte> b = bytes;
        if (b.Length >= 4 && b[0] == 0xff && b[1] == 0xd8 && b[2] == 0xff &&
            b[^2] == 0xff && b[^1] == 0xd9) return ".jpg";
        if (b.Length >= 33 && b[..8].SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }) &&
            b.Slice(12, 4).SequenceEqual("IHDR"u8) &&
            b[^12..].SequenceEqual(new byte[] { 0, 0, 0, 0, 73, 69, 78, 68, 174, 66, 96, 130 })) return ".png";
        if (b.Length >= 20 && b[..4].SequenceEqual("RIFF"u8) && b.Slice(8, 4).SequenceEqual("WEBP"u8) &&
            BinaryPrimitives.ReadUInt32LittleEndian(b.Slice(4, 4)) == b.Length - 8 &&
            (b.Slice(12, 4).SequenceEqual("VP8 "u8) || b.Slice(12, 4).SequenceEqual("VP8L"u8) ||
             b.Slice(12, 4).SequenceEqual("VP8X"u8))) return ".webp";
        return null;
    }
}
