using System;
using System.IO;
using Egami;
using Egami.Formats;
using Egami.Formats.Png;
using Egami.Pixels;

namespace ClassicMac.Resources.Decoders.Images;

/// <summary>Encodes decoded pictures as image files; <see cref="DecodeOptions.ImageEncoder"/> picks one.</summary>
public interface IImageEncoder
{
    /// <summary>The encoder's name, recorded in the manifest (<c>png</c>).</summary>
    string Name { get; }

    /// <summary>The files' extension, with the dot (<c>.png</c>).</summary>
    string Extension { get; }

    /// <summary>An image of <paramref name="width"/> × <paramref name="height"/> RGBA pixels (8 bits each, rows top down).</summary>
    byte[] Encode(int width, int height, ReadOnlySpan<byte> rgba);
}

/// <summary>PNG (ISO/IEC 15948): 8-bit RGBA, written by Egami's PNG writer. The pixels are exact.</summary>
public sealed class PngEncoder : IImageEncoder
{
    private static readonly PngWriterOptions Options = new() { ColorType = PngColorType.Rgba, BitDepth = 8 };

    /// <summary>The encoder.</summary>
    public static PngEncoder Instance { get; } = new();

    private PngEncoder()
    {
    }

    /// <inheritdoc/>
    public string Name => "png";

    /// <inheritdoc/>
    public string Extension => ".png";

    /// <inheritdoc/>
    public byte[] Encode(int width, int height, ReadOnlySpan<byte> rgba) => EgamiEncoding.Encode(width, height, rgba, PngFormat.Info, Options);
}

/// <summary>Hands RGBA pixels to one of Egami's writers.</summary>
internal static class EgamiEncoding
{
    public static byte[] Encode(int width, int height, ReadOnlySpan<byte> rgba, FormatInfo format, WriterOptions options)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(width, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(height, 1);
        var length = checked(width * height * 4);
        if (rgba.Length < length)
        {
            throw new ArgumentException("Fewer pixels than the size says.", nameof(rgba));
        }

        // A span cannot be wrapped, so the pixels are copied once into memory the raster can stand on.
        using var raster = Raster.Wrap<Rgba8>(rgba[..length].ToArray().AsMemory(), width, height, width * 4);
        using var output = new MemoryStream();
        raster.Save(output, format, options);
        return output.ToArray();
    }
}
