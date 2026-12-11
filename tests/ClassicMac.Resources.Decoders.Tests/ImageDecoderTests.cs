using System.Text.Json;
using ClassicMac.Core;
using ClassicMac.Resources.Export;

namespace ClassicMac.Resources.Decoders.Tests;

public class ImageDecoderTests
{
    private static (IReadOnlyList<DecodedFile> Files, List<Diagnostic> Diagnostics) Decode(
        Resource resource, DecodeOptions? options = null, params Resource[] others)
    {
        var fork = new ResourceFork();
        fork.Add(resource);
        foreach (var other in others)
        {
            fork.Add(other);
        }

        var diagnostics = new List<Diagnostic>();
        var decoder = ResourceDecoders.Create(options).Single(d => d.CanDecode(resource.Type));
        return (decoder.Decode(new DecodeInput(resource, resource.GetData(), fork, diagnostics: diagnostics)), diagnostics);
    }

    private static Resource Res(string type, short id, byte[] data) => new(FourCC.FromString(type), id, data);

    // RGBA of pixel (x, y).
    private static (byte R, byte G, byte B, byte A) Pixel((int Width, int Height, byte[] Rgba) image, int x, int y)
    {
        var at = (y * image.Width + x) * 4;
        return (image.Rgba[at], image.Rgba[at + 1], image.Rgba[at + 2], image.Rgba[at + 3]);
    }

    // A 32×32 1-bit image: the top row black, the rest white.
    private static byte[] TopRow() => [.. Enumerable.Repeat((byte)0xFF, 4), .. new byte[124]];

    [Fact]
    public void ICON_is_black_on_white()
    {
        var (files, diagnostics) = Decode(Res("ICON", 128, TopRow()));

        Assert.Empty(diagnostics);
        var image = TestPng.Read(Assert.Single(files).Content.Span);
        Assert.Equal((32, 32), (image.Width, image.Height));
        Assert.Equal((0, 0, 0, 255), Pixel(image, 5, 0));
        Assert.Equal((255, 255, 255, 255), Pixel(image, 5, 1));
    }

    [Fact]
    public void Icon_lists_use_their_mask_as_transparency()
    {
        // Image: top row black. Mask: only the top two rows.
        byte[] mask = [.. Enumerable.Repeat((byte)0xFF, 8), .. new byte[120]];
        var (files, _) = Decode(Res("ICN#", 128, [.. TopRow(), .. mask]));

        var image = TestPng.Read(files[0].Content.Span);
        Assert.Equal((0, 0, 0, 255), Pixel(image, 0, 0));
        Assert.Equal(255, Pixel(image, 0, 1).A);
        Assert.Equal(0, Pixel(image, 0, 2).A);
    }

    [Fact]
    public void Colour_icons_take_the_mask_of_their_icon_list()
    {
        var icl8 = Res("icl8", 128, Enumerable.Repeat((byte)0xFF, 1024).ToArray()); // colour 255: black
        byte[] mask = [.. Enumerable.Repeat((byte)0xFF, 4), .. new byte[124]];
        var list = Res("ICN#", 128, [.. new byte[128], .. mask]);

        var (files, diagnostics) = Decode(icl8, others: list);
        Assert.Empty(diagnostics);
        var image = TestPng.Read(files[0].Content.Span);
        Assert.Equal((0, 0, 0, 255), Pixel(image, 3, 0));
        Assert.Equal(0, Pixel(image, 3, 1).A);

        (files, diagnostics) = Decode(Res("icl8", 128, Enumerable.Repeat((byte)0xFF, 1024).ToArray())); // no ICN#: opaque, noted
        Assert.Equal(255, Pixel(TestPng.Read(files[0].Content.Span), 3, 1).A);
        Assert.Equal("image.no-mask", Assert.Single(diagnostics).Code);
    }

    [Fact]
    public void Lists_become_numbered_images()
    {
        var (files, _) = Decode(Res("SICN", 128, new byte[64])); // two 16×16 icons
        Assert.Equal([".1.png", ".2.png"], files.Select(f => f.Extension));
        Assert.Equal(16, TestPng.Read(files[1].Content.Span).Width);
    }

    [Fact]
    public void Cursors_come_with_their_hotspot_and_inverted_pixels()
    {
        // CURS: 16×16 data, 16×16 mask, hotspot (v, h). Data all set, mask only the first row: the rest inverts.
        byte[] curs = [.. Enumerable.Repeat((byte)0xFF, 32), 0xFF, 0xFF, .. new byte[30], 0, 3, 0, 5];

        var (files, diagnostics) = Decode(Res("CURS", 128, curs));

        Assert.Empty(diagnostics);
        Assert.Equal([".png", ".json"], files.Select(f => f.Extension));
        var json = JsonDocument.Parse(files[1].Content).RootElement;
        Assert.Equal((5, 3), (json.GetProperty("hotspot").GetProperty("h").GetInt32(), json.GetProperty("hotspot").GetProperty("v").GetInt32()));
        var rows = json.GetProperty("inverted").EnumerateArray().Select(r => r.GetString()).ToList();
        Assert.Equal(new string('0', 16), rows[0]);
        Assert.Equal(new string('1', 16), rows[1]);
    }

    [Fact]
    public void Patterns_are_eight_by_eight()
    {
        var (files, _) = Decode(Res("PAT ", 128, [0xAA, 0x55, 0xAA, 0x55, 0xAA, 0x55, 0xAA, 0x55]));
        var image = TestPng.Read(files[0].Content.Span);
        Assert.Equal((8, 8), (image.Width, image.Height));
        Assert.Equal((0, 0, 0, 255), Pixel(image, 0, 0));
        Assert.Equal((255, 255, 255, 255), Pixel(image, 1, 0));
    }

    // With IconFiles, a cursor also gives a .cur: the painted pixels at 16 × 16 with the cursor's hotspot; pixels the
    // cursor inverts are transparent there too (a 32-bit cursor cannot invert). Off by default.
    [Fact]
    public void Cursors_are_also_written_as_cur_files_when_asked()
    {
        byte[] curs = [.. Enumerable.Repeat((byte)0xFF, 32), 0xFF, 0xFF, .. new byte[30], 0, 3, 0, 5];

        var (plain, _) = Decode(Res("CURS", 128, curs));
        var (files, diagnostics) = Decode(Res("CURS", 128, curs), DecodeOptions.Default with { IconFiles = true });

        Assert.False(DecodeOptions.Default.IconFiles);
        Assert.Equal([".png", ".json"], plain.Select(f => f.Extension));
        Assert.Empty(diagnostics);
        Assert.Equal([".png", ".json", ".cur"], files.Select(f => f.Extension));
        using var cursor = Egami.Raster.Load<Egami.Pixels.Rgba8>(files[2].Content, Egami.Formats.Ico.CurFormat.Info);
        Assert.Equal((16, 16), (cursor.Width, cursor.Height));
        Assert.Equal(new Egami.Point(5, 3), Assert.IsType<Egami.Formats.Ico.IcoDetails>(cursor.Metadata.FormatDetails).Hotspot);
        var png = TestPng.Read(files[0].Content.Span);
        for (var y = 0; y < 16; y++)
        {
            for (var x = 0; x < 16; x++)
            {
                var (r, g, b, a) = Pixel(png, x, y);
                var c = cursor.Row(y)[x];
                Assert.Equal(a, c.A);
                if (a != 0)
                {
                    Assert.Equal((r, g, b), (c.R, c.G, c.B));
                }
            }
        }
    }

    private static byte[] Element(string type, byte[] data) =>
        [.. System.Text.Encoding.ASCII.GetBytes(type), (byte)((8 + data.Length) >> 24), (byte)((8 + data.Length) >> 16), (byte)((8 + data.Length) >> 8), (byte)(8 + data.Length), .. data];

    private static byte[] IconFamily(params byte[][] elements)
    {
        var body = elements.SelectMany(e => e).ToArray();
        return Element("icns", body);
    }

    // With IconFiles, an 'icns' family also gives a modern .icns: the deepest image of each size Egami's writer has
    // (128, 32 and 16; the 48 × 48 huge and 16 × 12 mini members have no entry size of their own), as PNG entries.
    [Fact]
    public void Icon_families_are_also_written_as_icns_files_when_asked()
    {
        byte[] large = [.. Enumerable.Repeat((byte)0xF0, 128), .. Enumerable.Repeat((byte)0xFF, 128)];   // 32 × 32
        byte[] small = [.. Enumerable.Repeat((byte)0x0F, 32), .. Enumerable.Repeat((byte)0xFF, 32)];     // 16 × 16
        byte[] huge = [.. new byte[288], .. Enumerable.Repeat((byte)0xFF, 288)];                          // 48 × 48
        var family = IconFamily(Element("ich#", huge), Element("ICN#", large), Element("ics#", small));

        var (plain, _) = Decode(Res("icns", 128, family));
        var (files, _) = Decode(Res("icns", 128, family), DecodeOptions.Default with { IconFiles = true });

        Assert.Equal([".ich.png", ".ICN.png", ".ics.png"], plain.Select(f => f.Extension));
        Assert.Equal([".ich.png", ".ICN.png", ".ics.png", ".icns"], files.Select(f => f.Extension));
        using var entries = Egami.Raster.LoadAll(files[3].Content, Egami.Formats.Icns.IcnsFormat.Info);
        Assert.Equal([16, 32], entries.Select(e => e.Width).Order());
        var thirtyTwo = TestPng.Read(files[1].Content.Span);
        var entry = (Egami.Raster<Egami.Pixels.Rgba8>)entries.Single(e => e.Width == 32);
        Assert.Equal(thirtyTwo.Rgba, System.Runtime.InteropServices.MemoryMarshal.AsBytes(Enumerable.Range(0, 32).SelectMany(y => entry.Row(y).ToArray()).ToArray().AsSpan()).ToArray());
    }

    // A version 1 picture: size, frame (0,0)–(4,4), picVersion 1, PaintRect (0,0)–(2,2) with the black pen, end.
    private static byte[] Picture(short bottom = 4, short right = 4) =>
        [0, 0, 0, 0, 0, 0, (byte)(bottom >> 8), (byte)bottom, (byte)(right >> 8), (byte)right, 0x11, 0x01, 0x31, 0, 0, 0, 0, 0, 2, 0, 2, 0xFF];

    [Fact]
    public void Pictures_are_drawn()
    {
        var (files, diagnostics) = Decode(Res("PICT", 128, Picture()));

        Assert.Empty(diagnostics);
        var image = TestPng.Read(Assert.Single(files).Content.Span);
        Assert.Equal((4, 4), (image.Width, image.Height));
        Assert.Equal((0, 0, 0, 255), Pixel(image, 1, 1));
        Assert.NotEqual((0, 0, 0, 255), Pixel(image, 3, 3));
    }

    // Text no bitmap font draws goes to the options' text fallback (none by default: nothing is drawn).
    [Fact]
    public void Picture_text_goes_to_the_text_fallback()
    {
        // Version 1, frame (0,0)–(4,4): LongText "A" at (v 3, h 1), end.
        byte[] picture = [0, 0, 0, 0, 0, 0, 0, 4, 0, 4, 0x11, 0x01, 0x28, 0, 3, 0, 1, 1, (byte)'A', 0xFF];
        var fallback = new Dot();

        var (plain, _) = Decode(Res("PICT", 128, picture));
        var (files, _) = Decode(Res("PICT", 128, picture), DecodeOptions.Default with { TextFallback = fallback });

        Assert.Null(DecodeOptions.Default.TextFallback);
        Assert.NotEqual((0, 0, 0, 255), Pixel(TestPng.Read(Assert.Single(plain).Content.Span), 1, 2));
        Assert.Equal("A", Assert.Single(fallback.Texts));
        Assert.Equal((0, 0, 0, 255), Pixel(TestPng.Read(Assert.Single(files).Content.Span), 1, 2));
    }

    // One ink pixel just above the pen.
    private sealed class Dot : ClassicMac.Graphics.QuickDraw.ITextFallback
    {
        public List<string> Texts { get; } = [];

        public ClassicMac.Graphics.QuickDraw.TextFallbackMask? Render(string text, ClassicMac.Graphics.QuickDraw.TextFallbackStyle style)
        {
            Texts.Add(text);
            return new ClassicMac.Graphics.QuickDraw.TextFallbackMask(1, 1, 0, 1, [1], 1);
        }
    }

    [Fact]
    public void Pictures_over_the_limit_and_damaged_resources_are_left_raw()
    {
        var (files, diagnostics) = Decode(Res("PICT", 128, Picture(30000, 30000)), DecodeOptions.Default with { MaxImagePixels = 1_000_000 });
        Assert.Empty(files);
        Assert.Equal("image.too-large", Assert.Single(diagnostics).Code);

        (files, diagnostics) = Decode(Res("ICN#", 128, new byte[10]));
        Assert.Empty(files);
        Assert.Equal("image.undecodable", Assert.Single(diagnostics).Code);
    }
}
