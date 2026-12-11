using Egami;
using Egami.Pixels;
using Xunit;

namespace ClassicMac.Graphics.Tests;

public sealed class RgbaBitmapTests
{
    [Fact]
    public void AsRaster_shares_the_bitmaps_pixels()
    {
        var bitmap = new RgbaBitmap(3, 2);
        bitmap[2, 1] = new RgbaColor(10, 20, 30, 40);

        using (Raster<Rgba8> raster = bitmap.AsRaster())
        {
            Assert.Equal((3, 2), (raster.Width, raster.Height));
            Assert.Equal(new Rgba8(10, 20, 30, 40), raster.Row(1)[2]);

            raster.Row(0)[1] = new Rgba8(1, 2, 3, 4);
        }

        // Written through the raster, and still there once it is disposed.
        Assert.Equal(new RgbaColor(1, 2, 3, 4), bitmap[1, 0]);
        Assert.Equal(new RgbaColor(10, 20, 30, 40), bitmap[2, 1]);
    }
}
