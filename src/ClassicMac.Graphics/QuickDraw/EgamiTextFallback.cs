using System;
using System.Collections.Generic;
using System.Numerics;
using Egami;
using Egami.Drawing;
using Egami.Fonts;
using Egami.Pixels;

namespace ClassicMac.Graphics.QuickDraw;

/// <summary>
/// Text no bitmap font draws, from TrueType or OpenType faces through Egami.Fonts and Egami.Drawing: the family the
/// picture names when the collection has it, else the first of <see cref="Families"/> it has, else its sans serif;
/// drawn one bit per pixel (<see cref="FontEdging.Alias"/>: a pixel is ink when its centre is inside the outline) into
/// QuickDraw's mask [ClassicMac: an approximation of the Mac's fonts, not what a Mac draws].
/// </summary>
/// <remarks>
/// Bold (face bit 1) and the system font (0: Charcoal, a heavy face) are matched bold, italic (bit 2) italic; a face
/// without them is emboldened or slanted. The system font is drawn at 92% of its size, as Charcoal's 12 points are
/// narrower than most fonts'. Thread-safe.
/// </remarks>
public sealed class EgamiTextFallback : ITextFallback
{
    private static readonly Lazy<EgamiTextFallback> system = new(() => new EgamiTextFallback(FontCollection.System));

    /// <summary>The families tried after the picture's own: the Mac's (Charcoal, Chicago, Charcoal CY), then Verdana, Tahoma and Arial.</summary>
    public static IReadOnlyList<string> DefaultFamilies { get; } = ["Charcoal", "Chicago", "Charcoal CY", "Verdana", "Tahoma", "Arial"];

    /// <summary>The fallback over the installed fonts (<see cref="FontCollection.System"/>) and <see cref="DefaultFamilies"/>.</summary>
    public static EgamiTextFallback System => system.Value;

    /// <summary>Creates a fallback that draws with <paramref name="fonts"/>.</summary>
    /// <param name="fonts">The faces to draw with.</param>
    /// <param name="families">The families tried, in order, after the one the picture names; default <see cref="DefaultFamilies"/>.</param>
    public EgamiTextFallback(FontCollection fonts, IEnumerable<string>? families = null)
    {
        ArgumentNullException.ThrowIfNull(fonts);
        Fonts = fonts;
        Families = families is null ? DefaultFamilies : [.. families];
    }

    /// <summary>The faces drawn with.</summary>
    public FontCollection Fonts { get; }

    /// <summary>The families tried, in order, after the one the picture names.</summary>
    public IReadOnlyList<string> Families { get; }

    /// <summary>The face <paramref name="style"/> is drawn with, and the bold or italic it lacks; null when the collection has none.</summary>
    public FontMatch? Match(TextFallbackStyle style)
    {
        bool bold = (style.Face & 1) != 0 || style.FontId == 0;
        var fontStyle = new FontStyle(bold ? 700 : 400, 5, (style.Face & 2) != 0 ? FontSlant.Italic : FontSlant.Upright);
        if (!string.IsNullOrEmpty(style.FontName) && Fonts.Match(style.FontName, fontStyle) is { } named)
        {
            return named;
        }

        foreach (var family in Families)
        {
            if (Fonts.Match(family, fontStyle) is { } match)
            {
                return match;
            }
        }

        return Fonts.Match(GenericFamily.SansSerif, fontStyle);
    }

    /// <inheritdoc/>
    public TextFallbackMask? Render(string text, TextFallbackStyle style)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (Match(style) is not { } match)
        {
            return null;
        }

        float size = style.Size <= 0 ? 12 : style.Size;
        var font = match.ToFont(style.FontId == 0 ? size * 0.92f : size) with { Edging = FontEdging.Alias, Subpixel = false, Hinting = FontHinting.Full };
        float advance = text.Length == 0 ? 0 : font.MeasureText(text).Advance;
        var extents = font.Extents;
        int ascent = (int)Math.Ceiling(extents.Ascent), descent = (int)Math.Ceiling(-extents.Descent);
        // Room around the run for overhangs: italic and synthetic bold reach past the advance.
        int pad = (int)Math.Ceiling(font.Size / 2);
        int width = (int)Math.Ceiling(advance) + 2 * pad, height = ascent + descent + 2 * pad;
        if (width <= 0 || height <= 0)
        {
            return null;
        }

        using var raster = Raster.Create<Rgba8>(width, height);
        if (text.Length > 0)
        {
            using var canvas = raster.CreateCanvas();
            canvas.DrawText(text, new Vector2(pad, pad + ascent), font, Rgba8.White);
        }

        var bits = new byte[width * height];
        for (int y = 0; y < height; y++)
        {
            var row = raster.Row(y);
            for (int x = 0; x < width; x++)
            {
                bits[y * width + x] = row[x].A >= 128 ? (byte)1 : (byte)0;
            }
        }

        return new TextFallbackMask(width, height, pad, pad + ascent, bits, MathF.Round(advance));
    }
}
