using ClassicMac.App.ViewModels;
using ClassicMac.Graphics;
using Egami;

namespace ClassicMac.App.Services;

// Resource ▸ Import's images: any file Egami reads (PNG, JPEG, BMP, GIF, TIFF, WebP…), as straight 8-bit RGBA.
internal sealed class EgamiImageReader : IImageReader
{
    /// <inheritdoc/>
    public RgbaBitmap Read(string path)
    {
        using var raster = Raster.Load(path);
        return RgbaBitmap.FromRaster(raster);
    }
}
