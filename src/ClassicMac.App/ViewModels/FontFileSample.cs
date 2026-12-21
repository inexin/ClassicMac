using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;
using ClassicMac.Files;
using ClassicMac.Graphics;
using ClassicMac.Resources.Decoders.Images;
using Egami;
using Egami.Drawing;
using Egami.Fonts;
using Egami.Pixels;

namespace ClassicMac.App.ViewModels;

/// <summary>
/// TrueType and OpenType font files (a data fork holding an <c>sfnt</c>: <c>.ttf</c>, <c>.otf</c>, <c>.ttc</c> files
/// from other systems, Mac OS X data-fork fonts) previewed as a sample drawn in the font by Egami.Fonts and Egami.Drawing.
/// Fonts in a suitcase's resources preview as their family instead.
/// </summary>
internal static class FontFileSample
{
    private const long MaxLength = 32L * 1024 * 1024;

    private static readonly HashSet<string> Types = new(StringComparer.Ordinal) { "tfil", "sfnt", "OTTO", "FFIL", "dfon" };

    private static readonly HashSet<string> Extensions = new(StringComparer.OrdinalIgnoreCase) { "ttf", "otf", "ttc", "dfont" };

    private const string Pangram = "The quick brown fox jumps over the lazy dog";

    /// <summary>A drawn sample: its PNG, size and what the font is ("TrueType · Geneva").</summary>
    internal sealed record Sample(byte[] Png, int Width, int Height, string Detail);

    /// <summary>The sample of a font file, or null when the file is no font file or Egami.Fonts cannot read it.</summary>
    public static Sample? Draw(MacFile file)
    {
        ArgumentNullException.ThrowIfNull(file);
        var name = file.Name.ToString();
        var dot = name.LastIndexOf('.');
        var byName = dot > 0 && Extensions.Contains(name[(dot + 1)..]);
        if (file.DataFork.Length is < 12 or > MaxLength || !(byName || Types.Contains(file.FinderInfo.Type.ToString())))
        {
            return null;
        }

        Typeface typeface;
        try
        {
            typeface = Typeface.FromMemory(file.DataFork.ToArray());
        }
        catch (Exception e) when (e is EgamiException or InvalidDataException or EndOfStreamException or ArgumentException)
        {
            return null;
        }

        return typeface.GlyphCount == 0 ? null : Render(typeface, $"{Kind(typeface, file.DataFork.ReadPrefix(4))} · {typeface.FamilyName}");
    }

    // What the font is: from the first four bytes when they are an sfnt version or a collection's tag; else (a .dfont file,
    // a suitcase's resource fork) from how the face stores its outlines.
    private static string Kind(Typeface typeface, ReadOnlySpan<byte> start) => start switch
    {
        [0x00, 0x01, 0x00, 0x00] or [(byte)'t', (byte)'r', (byte)'u', (byte)'e'] => "TrueType",
        [(byte)'O', (byte)'T', (byte)'T', (byte)'O'] => "OpenType",
        [(byte)'t', (byte)'t', (byte)'c', (byte)'f'] => "TrueType collection",
        _ => typeface.Outlines == FontOutlines.Cff ? "OpenType" : "TrueType",
    };

    // The family's name, the pangram at four sizes, and the digits, black on white.
    private static Sample Render(Typeface typeface, string detail)
    {
        float[] sizes = [12, 18, 24, 36];
        const float margin = 12;
        var lines = new List<(string Text, Font Font)> { (typeface.FamilyName, new Font(typeface, 24)) };
        foreach (var size in sizes)
        {
            lines.Add((Pangram, new Font(typeface, size)));
        }

        lines.Add(("0123456789 &?!.,;:()", new Font(typeface, 18)));
        float width = 0, height = margin;
        foreach (var (text, font) in lines)
        {
            width = Math.Max(width, font.MeasureText(text).Advance);
            height += font.Extents.LineHeight;
        }

        int w = (int)Math.Ceiling(width + 2 * margin), h = (int)Math.Ceiling(height + margin);
        using var raster = Raster.Create(w, h, Rgba8.White);
        using (var canvas = raster.CreateCanvas())
        {
            var y = margin;
            foreach (var (text, font) in lines)
            {
                var extents = font.Extents;
                y += extents.Ascent;
                canvas.DrawText(text, new Vector2(margin, y), font, Rgba8.Black);
                y += -extents.Descent + extents.LineGap;
            }
        }

        var bitmap = RgbaBitmap.FromRaster(raster);
        return new Sample(PngEncoder.Instance.Encode(bitmap.Width, bitmap.Height, bitmap.Pixels), w, h, detail);
    }
}
