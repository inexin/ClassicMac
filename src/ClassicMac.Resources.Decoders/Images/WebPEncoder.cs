using System;
using Egami.Formats.Webp;

namespace ClassicMac.Resources.Decoders.Images;

/// <summary>
/// Lossless WebP (RFC 9649; docs/formats/output/webp.md), written by Egami's WebP writer. The pixels are exact, as
/// PNG's, and the files usually smaller.
/// </summary>
public sealed class WebPEncoder : IImageEncoder
{
    private const int MaxSide = 16384;

    private static readonly WebpWriterOptions Options = new() { Lossless = true };

    /// <summary>The encoder.</summary>
    public static WebPEncoder Instance { get; } = new();

    private WebPEncoder()
    {
    }

    /// <inheritdoc/>
    public string Name => "webp";

    /// <inheritdoc/>
    public string Extension => ".webp";

    /// <inheritdoc/>
    /// <exception cref="ArgumentOutOfRangeException">A side under 1 or over 16,384 pixels, which VP8L cannot hold.</exception>
    public byte[] Encode(int width, int height, ReadOnlySpan<byte> rgba)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThan(width, MaxSide);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(height, MaxSide);
        return EgamiEncoding.Encode(width, height, rgba, WebpFormat.Info, Options);
    }
}
