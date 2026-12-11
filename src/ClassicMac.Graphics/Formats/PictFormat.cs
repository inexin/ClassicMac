using System;
using System.IO;
using ClassicMac.Graphics.Pict;
using Egami;
using Egami.Formats;
using Egami.Pixels;
using static ClassicMac.Graphics.Formats.EgamiFormatReading;

namespace ClassicMac.Graphics.Formats;

/// <summary>
/// QuickDraw pictures as an Egami format: a <c>.pict</c> file (the 512-byte application header, then the picture) or
/// a bare picture as a <c>PICT</c> resource holds it, drawn by <see cref="PictReader"/>; saved by <see cref="PictWriter"/>
/// (docs/formats/graphics/pict.md §5).
/// </summary>
/// <remarks>
/// PICT has no magic number. Probing finds a <c>.pict</c> file (<see cref="PictHeader.IsPictFile"/>) and a bare version
/// 2 picture, whose version and header opcodes are a signature; a bare version 1 picture, with only a two-byte version
/// opcode, is read when the format is named. Options: <see cref="PictFormatReaderOptions"/> and
/// <see cref="PictFormatWriterOptions"/>.
/// </remarks>
public static class PictFormat
{
    /// <summary>The format: name "PICT", extensions pict, pct and pic.</summary>
    public static FormatInfo Info { get; } = new()
    {
        Name = "PICT",
        MimeTypes = ["image/x-pict"],
        Extensions = ["pict", "pct", "pic"],
        SignatureLength = PictHeader.FileHeaderSize + PictHeader.SignatureLength,
        Matches = Matches,
        Reader = new Reader(),
        Writer = new Writer(),
    };

    private static bool Matches(ReadOnlySpan<byte> header)
    {
        var data = header.ToArray();
        return PictHeader.IsPictFile(data) || (PictHeader.IsPicture(data) && !(data[10] == 0x11 && data[11] == 0x01));
    }

    private sealed class Reader : IFormatReader
    {
        public RasterInfo ReadInfo(EgamiInput input, ReaderOptions options)
        {
            var (width, height) = Size(input, ReadAll(input), options);
            return Info(PictFormat.Info, width, height);
        }

        public Raster<TPixel> Read<TPixel>(EgamiInput input, ReaderOptions options)
            where TPixel : unmanaged, IPixelType<TPixel>
        {
            var data = ReadAll(input);
            var (width, height) = Size(input, data, options);
            CheckSize(input, width, height);
            var picture = (options as PictFormatReaderOptions)?.Picture ?? PictDecodeOptions.Default;
            var bitmap = Decode(input, () => PictReader.Decode(data, picture, input.CancellationToken));
            return ToRaster<TPixel>(input, bitmap);
        }

        public Raster Read(EgamiInput input, ReaderOptions options) => Read<Rgba8>(input, options);

        // The canvas PictReader draws: the bounds, or the frame when the options ask for it. A header that is no
        // picture's is corrupt data here (PictHeader says NotSupportedException).
        private static (int Width, int Height) Size(EgamiInput input, byte[] data, ReaderOptions options)
        {
            var picture = (options as PictFormatReaderOptions)?.Picture ?? PictDecodeOptions.Default;
            PictInfo info;
            try
            {
                info = Decode(input, () => PictHeader.ReadInfo(new MemoryStream(data, writable: false)));
            }
            catch (NotSupportedException e)
            {
                throw new CorruptDataException(input.FormatName, -1, e.Message, e);
            }

            var rect = picture.Resolution == PictResolution.PictureFrame ? info.PictureFrame : info.Bounds;
            return (Math.Max(1, rect.Width), Math.Max(1, rect.Height));
        }
    }

    private sealed class Writer : IFormatWriter
    {
        public void Write<TPixel>(Raster<TPixel> raster, Stream output, WriterOptions options)
            where TPixel : unmanaged, IPixelType<TPixel>
        {
            ArgumentNullException.ThrowIfNull(raster);
            var bitmap = RgbaBitmap.FromRaster(raster);
            PictWriter.Write(output, bitmap, (options as PictFormatWriterOptions)?.Picture);
        }
    }
}
