using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ClassicMac.Files;
using ClassicMac.Graphics;
using ClassicMac.Graphics.QuickTime;
using ClassicMac.Resources.Decoders.Images;
using Egami;
using Egami.Pixels;

namespace ClassicMac.App.ViewModels;

/// <summary>
/// Picture files previewed as their image: MacPaint documents and QuickTime image files by ClassicMac's decoders, and
/// every format Egami reads (JPEG, PNG, GIF, BMP, WebP, TIFF, TGA, PSD, ICO, ICNS, AVIF and the rest) by Egami. A file
/// is taken by its type or its name's extension, or, with no type of its own, by a format's signature; the bytes must
/// then decode.
/// </summary>
internal static class FilePictures
{
    // Larger files stay in Hex.
    private const long MaxLength = 64L * 1024 * 1024;

    private static readonly HashSet<string> CommonTypes = new(StringComparer.Ordinal)
    {
        "JPEG", "GIFf", "GIF ", "PNGf", "PNG ", "BMP ", "BMPp", "TIFF", "TPIC", "8BPS",
    };

    // Every extension the formats Egami reads claim.
    private static readonly HashSet<string> CommonExtensions = new(
        EgamiContext.Default.Formats.Where(f => f.Reader is not null).SelectMany(f => f.Extensions), StringComparer.OrdinalIgnoreCase);

    // Formats taken from a file with no type by their signature alone: those whose signature is a real magic number
    // (TGA has none, so an untyped file is never taken for one).
    private static readonly HashSet<string> SignedFormats = new(StringComparer.Ordinal)
    {
        "JPEG", "PNG", "GIF", "BMP", "WebP", "TIFF",
    };

    /// <summary>A decoded picture file: its PNG, size and format's name.</summary>
    internal sealed record Picture(byte[] Png, int Width, int Height, string Format);

    /// <summary>The picture a file holds, or null when it is no picture file or does not decode.</summary>
    public static Picture? Read(MacFile file)
    {
        ArgumentNullException.ThrowIfNull(file);
        if (file.DataFork.Length is 0 or > MaxLength)
        {
            return null;
        }

        var type = file.FinderInfo.Type.ToString();
        var extension = Extension(file.Name.ToString());
        try
        {
            if (type == "PNTG" || extension is "mac" or "pntg" or "pnt")
            {
                var data = file.DataFork.ToArray();
                return type == "PNTG" || MacPaintFile.IsMacPaintFile(data) ? Encode(MacPaintFile.Decode(data), "MacPaint") : null;
            }

            if (type == "qtif" || extension is "qtif" or "qti" or "qif")
            {
                var data = file.DataFork.ToArray();
                return QuickTimeImageFile.IsQuickTimeImageFile(data) ? Encode(QuickTimeImageFile.Decode(data), "QuickTime image") : null;
            }

            var untyped = file.FinderInfo.Type == default || type == "????";
            var named = CommonTypes.Contains(type) || (extension is not null && CommonExtensions.Contains(extension));
            if (!named && !untyped)
            {
                return null;
            }

            var bytes = file.DataFork.ToArray();
            var format = Raster.Probe(bytes).Format;
            if (!named && !SignedFormats.Contains(format.Name))
            {
                return null;
            }

            using var raster = Raster.Load<Rgba8>(bytes, format);
            return Encode(RgbaBitmap.FromRaster(raster), format.Name);
        }
        catch (Exception e) when (e is EgamiException or InvalidDataException or NotSupportedException or EndOfStreamException or IOException)
        {
            return null;
        }
    }

    private static string? Extension(string name)
    {
        var dot = name.LastIndexOf('.');
        return dot > 0 && dot < name.Length - 1 ? name[(dot + 1)..].ToLowerInvariant() : null;
    }

    private static Picture Encode(RgbaBitmap bitmap, string format) =>
        new(PngEncoder.Instance.Encode(bitmap.Width, bitmap.Height, bitmap.Pixels), bitmap.Width, bitmap.Height, format);
}
