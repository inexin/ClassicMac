using ClassicMac.Graphics.Pict;
using Egami.Formats;

namespace ClassicMac.Graphics.Formats;

/// <summary>Reader options for <see cref="PictFormat"/> and <see cref="QuickTimeImageFormat"/>: how the picture is drawn.</summary>
public sealed record PictFormatReaderOptions : ReaderOptions
{
    /// <summary>
    /// The picture's decoding options: QuickDraw version, screen depth, bitmap fonts, text fallback, resolution and the
    /// codec for QuickTime images (<see cref="PictDecodeOptions.ImageCodec"/>, also used for QTIF files). Default
    /// <see cref="PictDecodeOptions.Default"/>.
    /// </summary>
    public PictDecodeOptions Picture { get; init; } = PictDecodeOptions.Default;
}

/// <summary>Writer options for <see cref="PictFormat"/>.</summary>
public sealed class PictFormatWriterOptions : WriterOptions
{
    /// <summary>
    /// How the picture is written: pixel format, palette, resolution, ICC profile, and whether the 512-byte file header
    /// comes first (<see cref="PictWriteOptions.FileHeader"/>, on by default). Default 32-bit with the header.
    /// </summary>
    public PictWriteOptions Picture { get; init; } = new();
}
