using ClassicMac.App.ViewModels;
using ClassicMac.Core;
using ClassicMac.Resources;
using ClassicMac.Resources.Decoders.Images;

namespace ClassicMac.App.Tests;

// Export ▸ Images as WebP and Export ▸ Loadable Fonts (output/webp.md, outline-fonts.md §3.1): the exports write images
// as lossless WebP and TrueType fonts made loadable; both off by default, kept between sessions; previews unchanged.
// Export ▸ Icons as .icns and .cur, also off by default, writes cursors and icon families as .cur and .icns too.
public sealed class ExportFormatTests : IDisposable
{
    private readonly string folder = Directory.CreateTempSubdirectory("cm-exportformat").FullName;

    public void Dispose() => Directory.Delete(folder, recursive: true);

    [Fact]
    public void The_choices_are_off_by_default_and_kept()
    {
        var settings = new MemorySettingsStore();
        var model = new MainViewModel(settings);
        Assert.False(model.WebPImages);
        Assert.False(model.LoadableFonts);
        Assert.Same(PngEncoder.Instance, model.ExportActions.CurrentDecodeOptions.ImageEncoder);
        Assert.False(model.ExportActions.CurrentDecodeOptions.LoadableFonts);

        model.WebPImages = true;
        model.LoadableFonts = true;

        Assert.Same(WebPEncoder.Instance, model.ExportActions.CurrentDecodeOptions.ImageEncoder);
        Assert.True(model.ExportActions.CurrentDecodeOptions.LoadableFonts);
        Assert.Equal(("webp", true), (settings.Load().ImageFormat, settings.Load().LoadableFonts));
        var again = new MainViewModel(settings);                                             // the next session
        Assert.Equal((true, true), (again.WebPImages, again.LoadableFonts));
    }

    // Extract All writes the icon as WebP and the font made loadable; the preview stays PNG.
    [Fact]
    public async Task Extract_all_writes_WebP_images_and_loadable_fonts()
    {
        var fork = new ResourceFork();
        var icon = new byte[256];
        icon[0] = 0xF0;
        fork.Add(new Resource(FourCC.FromString("ICN#"), 128, icon));
        var sfnt = ClassicMac.Graphics.Tests.Fonts.TrueTypeBuilder.Mac().Build();
        fork.Add(new Resource(FourCC.FromString("sfnt"), 128, sfnt));
        var path = Path.Combine(folder, "Things.rsrc");
        File.WriteAllBytes(path, fork.ToArray());
        var model = new MainViewModel(new MemorySettingsStore()) { FilePicker = new EditTestsBase.Picker(folder) };
        var input = (await model.OpenAsync(path))!;
        await input.EnsureLoadedAsync();
        model.WebPImages = true;
        model.LoadableFonts = true;

        model.Selected = input;
        await model.ExportActions.ExtractAllCommand.ExecuteAsync(null);

        var target = Directory.GetDirectories(folder).Single();
        Assert.True(File.Exists(Path.Combine(target, "ICN#", "128.webp")));
        Assert.Equal(Egami.Fonts.LoadableFont.Make(Egami.Fonts.Typeface.FromMemory(sfnt)).Data, File.ReadAllBytes(Path.Combine(target, "sfnt", "128.ttf")));
        model.Selected = input.Children.OfType<ResourceTypeNode>().Single(t => t.Type.ToString() == "ICN#").Children[0];
        await model.PreviewTask;
        Assert.NotEmpty(model.Preview.Images);
    }

    // Export ▸ Icons as .icns and .cur (off by default, kept): the exports also write cursors as .cur and icon
    // families as .icns (DecodeOptions.IconFiles).
    [Fact]
    public async Task Extract_all_also_writes_cur_and_icns_files_when_chosen()
    {
        var fork = new ResourceFork();
        fork.Add(new Resource(FourCC.FromString("CURS"), 128, (byte[])[.. Enumerable.Repeat((byte)0xFF, 64), 0, 3, 0, 5]));
        byte[] large = [.. Enumerable.Repeat((byte)0xF0, 128), .. Enumerable.Repeat((byte)0xFF, 128)];
        fork.Add(new Resource(FourCC.FromString("icns"), 128, (byte[])[.. "icns"u8, 0, 0, 0x01, 0x10, .. "ICN#"u8, 0, 0, 0x01, 0x08, .. large]));
        var path = Path.Combine(folder, "Icons.rsrc");
        File.WriteAllBytes(path, fork.ToArray());
        var settings = new MemorySettingsStore();
        var model = new MainViewModel(settings) { FilePicker = new EditTestsBase.Picker(folder) };
        var input = (await model.OpenAsync(path))!;
        await input.EnsureLoadedAsync();

        Assert.False(model.IconFiles);
        Assert.False(model.ExportActions.CurrentDecodeOptions.IconFiles);
        model.IconFiles = true;
        Assert.True(model.ExportActions.CurrentDecodeOptions.IconFiles);
        Assert.True(settings.Load().IconFiles);
        Assert.True(new MainViewModel(settings).IconFiles);
        model.Selected = input;
        await model.ExportActions.ExtractAllCommand.ExecuteAsync(null);

        var target = Directory.GetDirectories(folder).Single();
        Assert.True(File.Exists(Path.Combine(target, "CURS", "128.cur")));
        Assert.True(File.Exists(Path.Combine(target, "icns", "128.icns")));
    }
}
