using System.Text;
using ClassicMac.Graphics.Formats;
using ClassicMac.Graphics.Pict;
using ClassicMac.Graphics.QuickDraw;
using ClassicMac.Graphics.QuickTime;
using Egami;
using Egami.Formats;
using Egami.Pixels;
using Xunit;

namespace ClassicMac.Graphics.Tests;

// The Mac's own image formats as Egami formats: PICT (bare and with the 512-byte file header), QuickTime image files
// and MacPaint documents load, probe and (PICT) save through Egami once registered with WithClassicMacFormats.
public class EgamiFormatTests
{
    private static readonly EgamiContext Context = EgamiContext.Default.WithClassicMacFormats();

    // A version 2 picture, frame (0,0)–(4,6): PaintRect (1,1)–(3,4) in the black pen.
    private static byte[] Picture() => PictBuilder.V2(0, 0, 4, 6).Align().U16(0x0031).Rect(1, 1, 3, 4).Align().U16(0x00FF).ToArray();

    private static byte[] PictFile(byte[] picture) => [.. new byte[PictHeader.FileHeaderSize], .. picture];

    // Version 1, frame (0,0)–(4,4): PaintRect (0,0)–(2,2), end.
    private static readonly byte[] Version1 = [0, 0, 0, 0, 0, 0, 0, 4, 0, 4, 0x11, 0x01, 0x31, 0, 0, 0, 0, 0, 2, 0, 2, 0xFF];

    private static byte[] Atom(string type, byte[] content)
    {
        int size = content.Length + 8;
        return [(byte)(size >> 24), (byte)(size >> 16), (byte)(size >> 8), (byte)size, .. Encoding.ASCII.GetBytes(type), .. content];
    }

    // A 2 × 1 raw QTIF: red, blue.
    private static byte[] Qtif()
    {
        byte[] pixels = [0, 255, 0, 0, 0, 0, 0, 255];
        var description = new PictBuilder().U16(0).U16(86).Bytes("raw "u8.ToArray()).Zeros(8).U16(0).U16(0).Zeros(4)
            .Zeros(8).U16(2).U16(1).U16(72).U16(0).U16(72).U16(0)
            .U16(0).U16(pixels.Length).U16(1).U8(0).Zeros(31).U16(32).U16(0xFFFF).ToArray();
        return [.. Atom("idsc", description), .. Atom("idat", pixels)];
    }

    // A MacPaint document: row 0 eight black bytes then white, every other row white.
    private static byte[] MacPaintDocument()
    {
        var b = new List<byte>(new byte[512]);
        b[3] = 2;
        b.AddRange(new byte[] { 0xF9, 0xFF, 0xC1, 0x00 });
        for (int row = 1; row < 720; row++)
        {
            b.AddRange(new byte[] { 0xB9, 0x00 });
        }

        return [.. b];
    }

    private static void AssertSamePixels(RgbaBitmap expected, Raster<Rgba8> actual)
    {
        Assert.Equal((expected.Width, expected.Height), (actual.Width, actual.Height));
        for (var y = 0; y < expected.Height; y++)
        {
            var row = actual.Row(y);
            for (var x = 0; x < expected.Width; x++)
            {
                var c = expected[x, y];
                Assert.Equal(new Rgba8(c.R, c.G, c.B, c.A), row[x]);
            }
        }
    }

    [Fact]
    public void The_formats_describe_themselves()
    {
        Assert.Equal("PICT", PictFormat.Info.Name);
        Assert.Equal(["pict", "pct", "pic"], PictFormat.Info.Extensions);
        Assert.NotNull(PictFormat.Info.Writer);
        Assert.Equal("QTIF", QuickTimeImageFormat.Info.Name);
        Assert.Equal(["qtif", "qti"], QuickTimeImageFormat.Info.Extensions);
        Assert.Null(QuickTimeImageFormat.Info.Writer);
        Assert.Equal("MacPaint", MacPaintFormat.Info.Name);
        Assert.Equal(["mac", "pntg", "pnt"], MacPaintFormat.Info.Extensions);
        Assert.Null(MacPaintFormat.Info.Writer);
    }

    // Registration: all three, or one at a time; Egami's default context knows none of them.
    [Fact]
    public void Registration_adds_the_formats_to_a_context()
    {
        Assert.DoesNotContain(EgamiContext.Default.Formats, f => f.Name is "PICT" or "QTIF" or "MacPaint");
        Assert.Contains(PictFormat.Info, Context.Formats);
        Assert.Contains(QuickTimeImageFormat.Info, Context.Formats);
        Assert.Contains(MacPaintFormat.Info, Context.Formats);
        Assert.Contains(PictFormat.Info, EgamiContext.Default.WithPict().Formats);
        Assert.DoesNotContain(MacPaintFormat.Info, EgamiContext.Default.WithPict().Formats);
        Assert.Contains(QuickTimeImageFormat.Info, EgamiContext.Default.WithQuickTimeImage().Formats);
        Assert.Contains(MacPaintFormat.Info, EgamiContext.Default.WithMacPaint().Formats);
        Assert.Throws<ArgumentNullException>(() => ClassicMacFormats.WithClassicMacFormats(null!));
    }

    // A .pict file (512-byte header) and a bare version 2 picture are found by their signature and drawn as
    // PictReader draws them.
    [Fact]
    public void Pictures_with_and_without_the_file_header_load_by_signature()
    {
        var picture = Picture();
        foreach (var data in new[] { picture, PictFile(picture) })
        {
            Assert.Same(PictFormat.Info, Raster.Probe(data, Context).Format);
            using var raster = Raster.Load<Rgba8>(data, Context);
            AssertSamePixels(PictReader.Decode(data), raster);
            Assert.Equal(new Rgba8(0, 0, 0, 255), raster.Row(1)[1]);
        }
    }

    // A bare version 1 picture has only a two-byte version opcode to go by, too weak to probe for: it loads when the
    // format is named. In a .pict file with an all-zero header it is recognized.
    [Fact]
    public void A_bare_version_1_picture_loads_when_named()
    {
        Assert.False(PictFormat.Info.Matches(Version1));
        using var raster = Raster.Load<Rgba8>(Version1, PictFormat.Info);
        AssertSamePixels(PictReader.Decode(Version1), raster);
        Assert.Same(PictFormat.Info, Raster.Probe(PictFile(Version1), Context).Format);
    }

    // Probing reads the size without drawing: the picture's bounds, a QTIF's description, MacPaint's 576 × 720.
    [Fact]
    public void Probing_gives_the_size()
    {
        var pict = Raster.Probe(Picture(), Context);
        Assert.Equal((6, 4, 1), (pict.Width, pict.Height, pict.FrameCount));
        var qtif = Raster.Probe(Qtif(), Context);
        Assert.Same(QuickTimeImageFormat.Info, qtif.Format);
        Assert.Equal((2, 1), (qtif.Width, qtif.Height));
        var paint = Raster.Probe(MacPaintDocument(), Context);
        Assert.Same(MacPaintFormat.Info, paint.Format);
        Assert.Equal((576, 720), (paint.Width, paint.Height));
    }

    [Fact]
    public void QuickTime_image_files_load()
    {
        using var raster = Raster.Load<Rgba8>(Qtif(), Context);

        AssertSamePixels(QuickTimeImageFile.Decode(Qtif()), raster);
        Assert.Equal(new Rgba8(255, 0, 0, 255), raster.Row(0)[0]);
        Assert.Equal(new Rgba8(0, 0, 255, 255), raster.Row(0)[1]);
    }

    [Fact]
    public void MacPaint_documents_load()
    {
        using var raster = Raster.Load<Rgba8>(MacPaintDocument(), Context);

        AssertSamePixels(MacPaintFile.Decode(MacPaintDocument()), raster);
        Assert.Equal(new Rgba8(0, 0, 0, 255), raster.Row(0)[63]);
        Assert.Equal(new Rgba8(255, 255, 255, 255), raster.Row(0)[64]);
    }

    // Any pixel type: the natural RGBA is converted.
    [Fact]
    public void Other_pixel_types_are_converted()
    {
        using var raster = Raster.Load<Gray8>(MacPaintDocument(), Context);

        Assert.Equal(0, raster.Row(0)[0].L);
        Assert.Equal(255, raster.Row(0)[100].L);
        using var natural = Raster.Load(MacPaintDocument(), Context);
        Assert.IsType<Raster<Rgba8>>(natural);
    }

    // From a stream and from a path with the extension: Load finds the format as for its own.
    [Fact]
    public void Streams_and_files_load()
    {
        using (var stream = new MemoryStream(PictFile(Picture())))
        {
            using var raster = Raster.Load<Rgba8>(stream, Context);
            Assert.Equal((6, 4), (raster.Width, raster.Height));
        }

        var path = Path.Combine(Path.GetTempPath(), $"classicmac-{Guid.NewGuid():N}.pict");
        try
        {
            File.WriteAllBytes(path, PictFile(Picture()));
            using var raster = Raster.Load<Rgba8>(path, Context);
            Assert.Equal((6, 4), (raster.Width, raster.Height));
        }
        finally
        {
            File.Delete(path);
        }
    }

    // Loading asynchronously, and cancelling: a cancelled token stops the load.
    [Fact]
    public async Task Loads_run_asynchronously_and_cancel()
    {
        using (var stream = new MemoryStream(Qtif()))
        {
            using var raster = await Raster.LoadAsync<Rgba8>(stream, Context, cancellationToken: TestContext.Current.CancellationToken);
            Assert.Equal((2, 1), (raster.Width, raster.Height));
        }

        using var cancelled = new CancellationTokenSource();
        await cancelled.CancelAsync();
        using var again = new MemoryStream(PictFile(Picture()));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Raster.LoadAsync<Rgba8>(again, Context, cancellationToken: cancelled.Token));
    }

    // The picture's options reach the decoder: here a text fallback, which the default leaves out.
    [Fact]
    public void Picture_options_reach_the_decoder()
    {
        var pict = PictBuilder.V2(0, 0, 4, 4).Align().U16(0x0028).Point(3, 1).Text("A").Align().U16(0x00FF).ToArray();
        var fallback = new Dot();

        using var plain = Raster.Load<Rgba8>(pict, PictFormat.Info);
        using var drawn = Raster.Load<Rgba8>(pict, PictFormat.Info, options: new PictFormatReaderOptions { Picture = new PictDecodeOptions { TextFallback = fallback } });

        Assert.NotEqual(new Rgba8(0, 0, 0, 255), plain.Row(2)[1]);
        Assert.Equal(new Rgba8(0, 0, 0, 255), drawn.Row(2)[1]);
        Assert.Equal("A", Assert.Single(fallback.Texts));
    }

    private sealed class Dot : ITextFallback
    {
        public List<string> Texts { get; } = [];

        public TextFallbackMask? Render(string text, TextFallbackStyle style)
        {
            Texts.Add(text);
            return new TextFallbackMask(1, 1, 0, 1, [1], 1);
        }
    }

    // Damaged data is Egami's CorruptDataException, an unsupported codec NotSupportedException, as for Egami's own formats; a picture over the context's size limit is refused
    // before it is drawn.
    [Fact]
    public void Errors_are_Egami_s()
    {
        var truncated = Picture()[..20];
        Assert.Throws<CorruptDataException>(() => Raster.Load<Rgba8>(truncated, PictFormat.Info));
        Assert.Throws<CorruptDataException>(() => Raster.Load<Rgba8>(new byte[40], PictFormat.Info));
        var codec = Atom("idsc", Qtif()[8..94].Select((b, i) => i is >= 4 and < 8 ? (byte)'x' : b).ToArray());
        Assert.Throws<NotSupportedException>(() => Raster.Load<Rgba8>(codec, QuickTimeImageFormat.Info));
        Assert.Throws<CorruptDataException>(() => Raster.Load<Rgba8>(MacPaintDocument()[..300], MacPaintFormat.Info));
        using (var truncated2 = Raster.Load<Rgba8>(MacPaintDocument()[..520], MacPaintFormat.Info))
        {
            Assert.Equal(new Rgba8(255, 255, 255, 255), truncated2.Row(700)[0]);   // rows a truncated document lacks stay white
        }

        var small = EgamiContext.Default.WithClassicMacFormats() with { Limits = new SafetyLimits { MaxPixels = 10 } };
        Assert.Throws<LimitExceededException>(() => Raster.Load<Rgba8>(Picture(), small));
    }

    // Saving writes a .pict file (or, with FileHeader off, a bare picture) that PictReader reads back exactly.
    [Fact]
    public void Pictures_save()
    {
        using var raster = Raster.Create(3, 2, new Rgba8(10, 200, 30, 255));
        raster.Row(1)[2] = new Rgba8(250, 0, 5, 255);

        using var file = new MemoryStream();
        raster.Save(file, PictFormat.Info);
        using var bare = new MemoryStream();
        raster.Save(bare, PictFormat.Info, new PictFormatWriterOptions { Picture = new PictWriteOptions { FileHeader = false } });

        Assert.True(PictHeader.IsPictFile(file.ToArray()));
        Assert.True(PictHeader.IsPicture(bare.ToArray()));
        foreach (var data in new[] { file.ToArray(), bare.ToArray() })
        {
            var back = PictReader.Decode(data);
            Assert.Equal((3, 2), (back.Width, back.Height));
            Assert.Equal(new RgbaColor(10, 200, 30), back[0, 0]);
            Assert.Equal(new RgbaColor(250, 0, 5), back[2, 1]);
        }
    }
}
