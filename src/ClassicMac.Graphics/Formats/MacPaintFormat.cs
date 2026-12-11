using Egami;
using Egami.Formats;
using Egami.Pixels;
using static ClassicMac.Graphics.Formats.EgamiFormatReading;

namespace ClassicMac.Graphics.Formats;

/// <summary>
/// MacPaint documents as an Egami format, read by <see cref="MacPaintFile"/>: 576 × 720, black on white, with or
/// without a MacBinary wrapper (docs/formats/graphics/macpaint.md §5). MacPaint has no magic number; probing uses
/// <see cref="MacPaintFile.IsMacPaintFile"/>. Read only.
/// </summary>
public static class MacPaintFormat
{
    // A MacBinary header, the MacPaint header and room for the first packed row.
    private const int Signature = 128 + MacPaintFile.HeaderSize + 160;

    /// <summary>The format: name "MacPaint", extensions mac, pntg and pnt.</summary>
    public static FormatInfo Info { get; } = new()
    {
        Name = "MacPaint",
        MimeTypes = ["image/x-macpaint"],
        Extensions = ["mac", "pntg", "pnt"],
        SignatureLength = Signature,
        Matches = header => MacPaintFile.IsMacPaintFile(header.ToArray()),
        Reader = new Reader(),
    };

    private sealed class Reader : IFormatReader
    {
        public RasterInfo ReadInfo(EgamiInput input, ReaderOptions options) => Info(MacPaintFormat.Info, MacPaintFile.Width, MacPaintFile.Height);

        public Raster<TPixel> Read<TPixel>(EgamiInput input, ReaderOptions options)
            where TPixel : unmanaged, IPixelType<TPixel>
        {
            CheckSize(input, MacPaintFile.Width, MacPaintFile.Height);
            var data = ReadAll(input);
            RgbaBitmap bitmap;
            try
            {
                // Rows a truncated document lacks stay white (MacPaintFile.Decode).
                bitmap = MacPaintFile.Decode(data);
            }
            catch (System.NotSupportedException e)
            {
                throw new CorruptDataException(input.FormatName, -1, e.Message, e);
            }

            return ToRaster<TPixel>(input, bitmap);
        }

        public Raster Read(EgamiInput input, ReaderOptions options) => Read<Rgba8>(input, options);
    }
}
