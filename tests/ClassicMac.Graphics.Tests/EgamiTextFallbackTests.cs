using ClassicMac.Graphics.Pict;
using ClassicMac.Graphics.QuickDraw;
using ClassicMac.Graphics.Tests.Fonts;
using Egami.Fonts;
using Xunit;

namespace ClassicMac.Graphics.Tests;

// EgamiTextFallback: text no bitmap strike draws, from a TrueType or OpenType face through Egami.Fonts and Egami.Drawing,
// one bit per pixel. The faces here are TrueTypeBuilder's Mac-only TrueType ('A' a 500 × 700 square in a 1000-unit
// em, advance 600; Mac OS Roman $8E 'é' another), as a Mac 'sfnt' holds one: Macintosh cmap and names only, no OS/2.
public class EgamiTextFallbackTests
{
    private static Typeface MacFace(string family = "Test Sans", uint version = 0x00010000u)
    {
        var builder = TrueTypeBuilder.Mac();
        builder.Tables["name"] = TrueTypeBuilder.MacNames((family, 1), ("Regular", 2), (family, 4), (family.Replace(" ", "", StringComparison.Ordinal), 6));
        var font = builder.Build();
        font[0] = (byte)(version >> 24);
        font[1] = (byte)(version >> 16);
        font[2] = (byte)(version >> 8);
        font[3] = (byte)version;
        return Typeface.FromMemory(font);
    }

    private static FontCollection Collection(params Typeface[] faces)
    {
        var fonts = new FontCollection();
        foreach (var face in faces)
        {
            fonts.Add(face);
        }

        return fonts;
    }

    private static int Ink(TextFallbackMask mask) => mask.Bits.Count(b => b != 0);

    // The check the plan asks for: Egami.Fonts reads a Mac-only TrueType face, with the 'true' scaler as well as
    // 1.0, maps Unicode through the Macintosh Roman cmap and names the family from the Macintosh names.
    [Theory]
    [InlineData(0x00010000u)]
    [InlineData(0x74727565u)]
    public void A_Mac_only_TrueType_face_loads(uint version)
    {
        var face = MacFace(version: version);

        Assert.Equal("Test Sans", face.FamilyName);
        Assert.Equal(1, face.GetGlyph('A'));
        Assert.Equal(2, face.GetGlyph('é'));
        Assert.Equal(600, face.GetAdvance(1));
    }

    // 'A' at 20 pixels: a 10 × 14 square on the baseline, the pen 12 pixels on; the mask's origin is the pen on the
    // baseline.
    [Fact]
    public void A_run_is_drawn_one_bit_per_pixel_with_the_pen_on_the_baseline()
    {
        var fallback = new EgamiTextFallback(Collection(MacFace()), ["Test Sans"]);

        var mask = fallback.Render("A", new TextFallbackStyle(3, 0, 20));

        Assert.NotNull(mask);
        Assert.Equal(12f, mask.Advance);
        Assert.Equal(10 * 14, Ink(mask));
        Assert.All(mask.Bits, b => Assert.True(b is 0 or 1));
        for (var y = 0; y < mask.Height; y++)
        {
            for (var x = 0; x < mask.Width; x++)
            {
                var inSquare = x >= mask.OriginX && x < mask.OriginX + 10 && y >= mask.OriginY - 14 && y < mask.OriginY;
                Assert.Equal(inSquare ? 1 : 0, mask.Bits[y * mask.Width + x]);
            }
        }
    }

    // Text arrives as Unicode (QuickDrawPort decodes Mac OS Roman), so 'é' finds the glyph at $8E of the Mac cmap.
    [Fact]
    public void Mac_Roman_characters_draw_through_the_Mac_cmap()
    {
        var fallback = new EgamiTextFallback(Collection(MacFace()), ["Test Sans"]);

        var mask = fallback.Render("é", new TextFallbackStyle(3, 0, 20));

        Assert.NotNull(mask);
        Assert.Equal(10 * 14, Ink(mask!));
    }

    // A family the picture names (its fontName opcode) is drawn in when installed, before the preferred families.
    [Fact]
    public void The_picture_s_font_name_comes_first()
    {
        var named = MacFace("Test Named");
        var fallback = new EgamiTextFallback(Collection(MacFace(), named), ["Test Sans"]);

        Assert.Same(named, fallback.Match(new TextFallbackStyle(3, 0, 12, "Test Named"))?.Typeface);
        Assert.Equal("Test Sans", fallback.Match(new TextFallbackStyle(3, 0, 12, "Not Installed"))?.Typeface.FamilyName);
        Assert.Equal("Test Sans", fallback.Match(new TextFallbackStyle(3, 0, 12))?.Typeface.FamilyName);
    }

    // The preferred families are tried in order; the first installed wins.
    [Fact]
    public void The_first_installed_preferred_family_is_used()
    {
        var fallback = new EgamiTextFallback(Collection(MacFace("Second"), MacFace("Third")), ["First", "Second", "Third"]);

        Assert.Equal("Second", fallback.Match(new TextFallbackStyle(3, 0, 12))?.Typeface.FamilyName);
    }

    // Bold (face bit 1) and the system font (0, Charcoal, a heavy face) are matched bold: a face without a bold is
    // emboldened, so the square gets wider ink. Italic (bit 2) is slanted.
    [Fact]
    public void Bold_italic_and_the_system_font_are_synthesized_from_a_regular_face()
    {
        var fallback = new EgamiTextFallback(Collection(MacFace()), ["Test Sans"]);

        Assert.Equal(FontSynthesis.None, fallback.Match(new TextFallbackStyle(3, 0, 12))?.Synthesis);
        Assert.Equal(FontSynthesis.Bold, fallback.Match(new TextFallbackStyle(3, 1, 12))?.Synthesis);
        Assert.Equal(FontSynthesis.Bold, fallback.Match(new TextFallbackStyle(0, 0, 12))?.Synthesis);
        Assert.Equal(FontSynthesis.Italic, fallback.Match(new TextFallbackStyle(3, 2, 12))?.Synthesis);
        var plain = fallback.Render("A", new TextFallbackStyle(3, 0, 20))!;
        var bold = fallback.Render("A", new TextFallbackStyle(3, 1, 20))!;
        Assert.True(Ink(bold) > Ink(plain));
    }

    // Size 0 is the font's default size, 12.
    [Fact]
    public void Size_zero_is_twelve()
    {
        var fallback = new EgamiTextFallback(Collection(MacFace()), ["Test Sans"]);

        Assert.Equal(7f, fallback.Render("A", new TextFallbackStyle(3, 0, 0))!.Advance);
    }

    // Nothing to draw with: an empty collection and no generic sans serif give null, which draws nothing.
    [Fact]
    public void No_face_draws_nothing()
    {
        var fallback = new EgamiTextFallback(new FontCollection(), ["Test Sans"]);

        Assert.Null(fallback.Render("A", new TextFallbackStyle(3, 0, 12)));
    }

    // An empty run is an empty mask with no advance.
    [Fact]
    public void An_empty_run_has_no_ink_and_no_advance()
    {
        var fallback = new EgamiTextFallback(Collection(MacFace()), ["Test Sans"]);

        var mask = fallback.Render("", new TextFallbackStyle(3, 0, 12));

        Assert.NotNull(mask);
        Assert.Equal(0f, mask!.Advance);
        Assert.Equal(0, Ink(mask));
    }

    [Fact]
    public void Arguments_are_checked()
    {
        Assert.Throws<ArgumentNullException>(() => new EgamiTextFallback(null!));
        Assert.Throws<ArgumentNullException>(() => new EgamiTextFallback(new FontCollection()).Render(null!, default));
    }

    // The default: the installed fonts, with the Mac's own faces first (Charcoal, Chicago, Charcoal CY), then Verdana,
    // Tahoma and Arial.
    [Fact]
    public void System_uses_the_installed_fonts_and_the_Mac_s_families_first()
    {
        Assert.Same(FontCollection.System, EgamiTextFallback.System.Fonts);
        Assert.Equal(["Charcoal", "Chicago", "Charcoal CY", "Verdana", "Tahoma", "Arial"], EgamiTextFallback.DefaultFamilies);
        Assert.Equal(EgamiTextFallback.DefaultFamilies, EgamiTextFallback.System.Families);
    }

    // Through a picture: a family the library lacks is drawn by the fallback, in the foreground colour.
    [Fact]
    public void A_picture_s_text_is_drawn_through_it()
    {
        var pict = PictBuilder.V2(0, 0, 30, 30).Align().U16(0x0003).U16(3).U16(0x000D).U16(20)
            .Align().U16(0x0028).Point(25, 5).Text("A").Align().U16(0x00FF).ToArray();
        var fallback = new EgamiTextFallback(Collection(MacFace()), ["Test Sans"]);

        var bitmap = PictReader.Decode(pict, new PictDecodeOptions { Fonts = new FontLibrary(), TextFallback = fallback });

        var black = 0;
        for (var y = 0; y < bitmap.Height; y++)
        {
            for (var x = 0; x < bitmap.Width; x++)
            {
                black += bitmap[x, y] == new RgbaColor(0, 0, 0) ? 1 : 0;
            }
        }

        Assert.Equal(10 * 14, black);
        Assert.Equal(new RgbaColor(0, 0, 0), bitmap[5, 24]);
        Assert.Equal(new RgbaColor(0, 0, 0), bitmap[14, 11]);
        Assert.NotEqual(new RgbaColor(0, 0, 0), bitmap[15, 24]);
        Assert.NotEqual(new RgbaColor(0, 0, 0), bitmap[5, 25]);
    }
}
