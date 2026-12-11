using System;
using Egami;
using Egami.Pixels;

namespace ClassicMac.Graphics;

/// <summary>
/// A decoded picture: 8-bit RGBA pixels, row-major, no row padding (stride = <see cref="Width"/> × 4).
/// Pixels a picture never draws stay transparent black.
/// </summary>
public sealed class RgbaBitmap
{
    /// <summary>Creates a transparent bitmap.</summary>
    public RgbaBitmap(int width, int height)
        : this(width, height, new byte[checked(width * height * 4)])
    {
    }

    /// <summary>Wraps an existing RGBA buffer of exactly <paramref name="width"/> × <paramref name="height"/> × 4 bytes.</summary>
    public RgbaBitmap(int width, int height, byte[] pixels)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);

        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);

        ArgumentNullException.ThrowIfNull(pixels);
        if (pixels.Length != width * height * 4)
        {
            throw new ArgumentException($"Expected {width * height * 4} bytes of RGBA data, got {pixels.Length}.", nameof(pixels));
        }

        Width = width;
        Height = height;
        Pixels = pixels;
    }

    /// <summary>Width in pixels.</summary>
    public int Width { get; }

    /// <summary>Height in pixels.</summary>
    public int Height { get; }

    /// <summary>The RGBA pixel data.</summary>
    public byte[] Pixels { get; }

    /// <summary>
    /// An Egami raster over the same pixels, without copying: what the raster draws shows in the bitmap and the other
    /// way round. Disposing it leaves the bitmap's pixels alone; an Egami operation that changes the size gives the
    /// raster pixels of its own.
    /// </summary>
    public Raster<Rgba8> AsRaster() => Raster.Wrap<Rgba8>(Pixels.AsMemory(), Width, Height, Width * 4);

    /// <summary>Gets or sets the pixel at (<paramref name="x"/>, <paramref name="y"/>).</summary>
    public RgbaColor this[int x, int y]
    {
        get
        {
            int i = Offset(x, y);
            return new RgbaColor(Pixels[i], Pixels[i + 1], Pixels[i + 2], Pixels[i + 3]);
        }
        set
        {
            int i = Offset(x, y);
            Pixels[i] = value.R;
            Pixels[i + 1] = value.G;
            Pixels[i + 2] = value.B;
            Pixels[i + 3] = value.A;
        }
    }

    private int Offset(int x, int y)
    {
        if ((uint)x >= (uint)Width)
        {
            throw new ArgumentOutOfRangeException(nameof(x));
        }

        if ((uint)y >= (uint)Height)
        {
            throw new ArgumentOutOfRangeException(nameof(y));
        }

        return (y * Width + x) * 4;
    }
}
