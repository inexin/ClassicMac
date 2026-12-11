using System;
using Egami;

namespace ClassicMac.Graphics.Formats;

/// <summary>
/// Registers the Mac's own image formats on an <see cref="EgamiContext"/>, as Egami's own optional formats register:
/// <c>Raster.Load</c>, <c>Raster.Probe</c> and <c>Save</c> with the returned context then read PICT pictures, QuickTime
/// image files and MacPaint documents (and write PICT). Egami's default context is left as it is; to make them part of
/// it, call <c>EgamiContext.SetDefault(new EgamiContext().WithClassicMacFormats())</c> once at startup.
/// </summary>
public static class ClassicMacFormats
{
    /// <summary>A copy of <paramref name="context"/> with PICT, QTIF and MacPaint registered.</summary>
    public static EgamiContext WithClassicMacFormats(this EgamiContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        return context.WithPict().WithQuickTimeImage().WithMacPaint();
    }

    /// <summary>A copy of <paramref name="context"/> with <see cref="PictFormat"/> registered.</summary>
    public static EgamiContext WithPict(this EgamiContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        return context.WithFormat(PictFormat.Info);
    }

    /// <summary>A copy of <paramref name="context"/> with <see cref="QuickTimeImageFormat"/> registered.</summary>
    public static EgamiContext WithQuickTimeImage(this EgamiContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        return context.WithFormat(QuickTimeImageFormat.Info);
    }

    /// <summary>A copy of <paramref name="context"/> with <see cref="MacPaintFormat"/> registered.</summary>
    public static EgamiContext WithMacPaint(this EgamiContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        return context.WithFormat(MacPaintFormat.Info);
    }
}
