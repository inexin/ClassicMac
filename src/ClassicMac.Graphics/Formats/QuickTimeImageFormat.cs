using System;
using ClassicMac.Graphics.Pict;
using ClassicMac.Graphics.QuickTime;
using Egami;
using Egami.Formats;
using Egami.Pixels;
using static ClassicMac.Graphics.Formats.EgamiFormatReading;

namespace ClassicMac.Graphics.Formats;

/// <summary>
/// QuickTime image files (QTIF) as an Egami format, read by <see cref="QuickTimeImageFile"/>: the built-in codecs, then
/// <see cref="PictDecodeOptions.ImageCodec"/> from <see cref="PictFormatReaderOptions"/>, by default
/// <see cref="EgamiImageCodec"/> (docs/formats/graphics/quicktime.md §5). Read only.
/// </summary>
public static class QuickTimeImageFormat
{
    /// <summary>The format: name "QTIF", extensions qtif and qti.</summary>
    public static FormatInfo Info { get; } = new()
    {
        Name = "QTIF",
        MimeTypes = ["image/x-quicktime"],
        Extensions = ["qtif", "qti"],
        SignatureLength = QuickTimeImageFile.SignatureLength,
        Matches = header => QuickTimeImageFile.IsQuickTimeImageFile(header.ToArray()),
        Reader = new Reader(),
    };

    private sealed class Reader : IFormatReader
    {
        public RasterInfo ReadInfo(EgamiInput input, ReaderOptions options)
        {
            var description = Description(input, ReadAll(input));
            return Info(QuickTimeImageFormat.Info, description.Width, description.Height);
        }

        public Raster<TPixel> Read<TPixel>(EgamiInput input, ReaderOptions options)
            where TPixel : unmanaged, IPixelType<TPixel>
        {
            var data = ReadAll(input);
            var description = Description(input, data);
            CheckSize(input, description.Width, description.Height);
            var codec = (options as PictFormatReaderOptions)?.Picture.ImageCodec;
            var bitmap = Decode(input, () => QuickTimeImageFile.Decode(data, codec));
            return ToRaster<TPixel>(input, bitmap);
        }

        public Raster Read(EgamiInput input, ReaderOptions options) => Read<Rgba8>(input, options);

        // A file without a readable image description is corrupt data here.
        private static PictImageDescription Description(EgamiInput input, byte[] data)
        {
            try
            {
                return Decode(input, () => QuickTimeImageFile.ReadDescription(data));
            }
            catch (NotSupportedException e)
            {
                throw new CorruptDataException(input.FormatName, -1, e.Message, e);
            }
        }
    }
}
