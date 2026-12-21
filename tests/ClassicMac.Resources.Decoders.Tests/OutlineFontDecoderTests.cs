using System.Text.Json;
using ClassicMac.Core;
using ClassicMac.Graphics.Tests;
using ClassicMac.Graphics.Tests.Fonts;
using ClassicMac.Resources.Export;

namespace ClassicMac.Resources.Decoders.Tests;

// The 'sfnt' export (outline-fonts.md §5): the data as it is, and a JSON summary of the table directory and, when
// Egami.Fonts reads the font, its names.
public sealed class OutlineFontDecoderTests
{
    private static (IReadOnlyList<DecodedFile> Files, List<Diagnostic> Diagnostics) Decode(byte[] sfnt, DecodeOptions? options = null)
    {
        var resource = new Resource(FourCC.FromString("sfnt"), 128, sfnt);
        var fork = new ResourceFork();
        fork.Add(resource);
        var diagnostics = new List<Diagnostic>();
        var decoder = ResourceDecoders.Create(options ?? DecodeOptions.Default).First(d => d.CanDecode(resource.Type));
        return (decoder.Decode(new DecodeInput(resource, sfnt, fork, diagnostics: diagnostics)), diagnostics);
    }

    [Fact]
    public void A_TrueType_font_exports_as_it_is_with_its_tables_and_names()
    {
        var sfnt = TrueTypeBuilder.Mac().Build();

        var (files, diagnostics) = Decode(sfnt);

        var json = JsonDocument.Parse(files[1].Content).RootElement;
        Assert.Empty(diagnostics);
        Assert.Equal(".ttf", files[0].Extension);
        Assert.Equal(sfnt, files[0].Content.ToArray());
        Assert.True(json.GetProperty("trueType").GetBoolean());
        Assert.Equal(["cmap", "glyf", "head", "hhea", "hmtx", "loca", "maxp", "name"],
            json.GetProperty("tables").EnumerateArray().Select(t => t.GetProperty("tag").GetString()));
        Assert.Equal(("Test Sans", "Regular", "Test Sans"),
            (json.GetProperty("familyName").GetString(), json.GetProperty("subfamilyName").GetString(), json.GetProperty("fullName").GetString()));
    }

    [Fact]
    public void A_font_Egami_cannot_read_still_exports_with_its_tables_and_no_names()
    {
        var sfnt = FontBuilder.Sfnt(); // glyf and name tables, no glyph data

        var (files, diagnostics) = Decode(sfnt);

        var json = JsonDocument.Parse(files[1].Content).RootElement;
        Assert.Empty(diagnostics);
        Assert.Equal(sfnt, files[0].Content.ToArray());
        Assert.Equal(["glyf", "name"], json.GetProperty("tables").EnumerateArray().Select(t => t.GetProperty("tag").GetString()));
        Assert.Equal(JsonValueKind.Null, json.GetProperty("familyName").ValueKind);
    }

    [Fact]
    public void Loadable_fonts_asked_of_a_font_Egami_cannot_read_exports_it_as_it_is_and_says_so()
    {
        var sfnt = FontBuilder.Sfnt();

        var (files, diagnostics) = Decode(sfnt, DecodeOptions.Default with { LoadableFonts = true });

        Assert.Equal(sfnt, files[0].Content.ToArray());
        Assert.False(JsonDocument.Parse(files[1].Content).RootElement.TryGetProperty("loadable", out _));
        Assert.Equal(["font.unreadable"], diagnostics.Select(d => d.Code));
    }

    [Fact]
    public void A_table_directory_that_runs_past_the_data_is_reported()
    {
        var sfnt = TrueTypeBuilder.Mac().Build();

        var (files, diagnostics) = Decode(sfnt[..100]);

        Assert.Contains("font.short", diagnostics.Select(d => d.Code));
        Assert.Equal(".ttf", files[0].Extension);
    }

    [Fact]
    public void An_sfnt_under_12_bytes_is_undecodable()
    {
        var (files, diagnostics) = Decode([0, 1, 0, 0, 0, 0]);

        Assert.Empty(files);
        Assert.Equal(["font.undecodable"], diagnostics.Select(d => d.Code));
    }
}
