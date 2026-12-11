using System.Runtime.InteropServices;
using Egami;
using Egami.Formats.Png;
using Egami.Formats.Webp;
using Egami.Pixels;

namespace ClassicMac.Resources.Decoders.Tests;

// Reads back the images the decoders write (PNG, or WebP when asked for) to their 8-bit RGBA pixels, through Egami's
// readers: tests compare pixels, never the encoder's bytes.
internal static class TestPng
{
    public static bool IsImage(string extension) =>
        extension.EndsWith(".png", StringComparison.Ordinal) || extension.EndsWith(".webp", StringComparison.Ordinal);

    public static (int Width, int Height, byte[] Rgba) Read(ReadOnlySpan<byte> image)
    {
        var bytes = image.ToArray();
        var format = bytes.AsSpan().StartsWith("RIFF"u8) ? WebpFormat.Info : PngFormat.Info;
        using var raster = Raster.Load<Rgba8>(bytes, format);
        var rgba = new byte[raster.Width * raster.Height * 4];
        for (var y = 0; y < raster.Height; y++)
        {
            MemoryMarshal.AsBytes(raster.Row(y)).CopyTo(rgba.AsSpan(y * raster.Width * 4));
        }

        return (raster.Width, raster.Height, rgba);
    }
}
