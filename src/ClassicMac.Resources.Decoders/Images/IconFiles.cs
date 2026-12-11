using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ClassicMac.Graphics;
using Egami;
using Egami.Formats.Icns;
using Egami.Formats.Ico;

namespace ClassicMac.Resources.Decoders.Images;

// Icons and cursors as modern files, through Egami's writers (docs/formats/output/export-manifest.md §3.10, §3.12).
internal static class IconFiles
{
    // The sizes an .icns entry has that classic members fill: it32 (128), the large (32) and the small (16) icons. The
    // huge (48) and mini (16 × 12) members have no entry of their own size.
    private static readonly int[] IcnsSizes = [128, 32, 16];

    // An .icns of the first (deepest) image of each entry size, as PNG entries; null when the family has none.
    public static byte[]? Icns(IEnumerable<RgbaBitmap?> deepestFirst)
    {
        var chosen = new List<RgbaBitmap>();
        foreach (var image in deepestFirst)
        {
            if (image is not null && image.Width == image.Height && IcnsSizes.Contains(image.Width) && chosen.All(c => c.Width != image.Width))
            {
                chosen.Add(image);
            }
        }

        if (chosen.Count == 0)
        {
            return null;
        }

        var rasters = chosen.Select(c => (Raster)c.AsRaster()).ToList();
        try
        {
            using var output = new MemoryStream();
            Raster.SaveAll(rasters, output, IcnsFormat.Info);
            return output.ToArray();
        }
        finally
        {
            foreach (var raster in rasters)
            {
                raster.Dispose();
            }
        }
    }

    // A .cur of the cursor's image with its hotspot (h, v), clamped into the image.
    public static byte[] Cur(RgbaBitmap image, int hotspotH, int hotspotV)
    {
        using var raster = image.AsRaster();
        using var output = new MemoryStream();
        var hotspot = new Point(Math.Clamp(hotspotH, 0, image.Width - 1), Math.Clamp(hotspotV, 0, image.Height - 1));
        raster.Save(output, CurFormat.Info, new IcoWriterOptions { Hotspot = hotspot });
        return output.ToArray();
    }
}
