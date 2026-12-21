# Changelog

What each release brings, in brief. The detail of every change is in the git history.

## Unreleased

First release of ClassicMac: libraries, a command line and a desktop app for classic Mac OS files.

**Reaching the files**
- Resource forks read and written as the Resource Manager does, with the System's compressed resources (`dcmp` 0–3).
- Wrappers and host folders: AppleSingle, AppleDouble, MacBinary I–III, BinHex, uuencode, PC Exchange, Basilisk II;
  read and written.
- Archives: StuffIt 1–5 and segmented archives, Compact Pro, DiskDoubler, PackIt, LHA, zip, tar and gzip with Mac
  data, self-extracting archives.
- Disk images: Disk Copy 4.2, NDIF (also written, segmented on request), DART, UDIF, partition maps, raw CDs and cue
  sheets, DiskDup+, ROM images.
- File systems: HFS, HFS Plus and HFSX (plain, wrapped, journaled), MFS, ISO 9660 and High Sierra, FAT.
- Any nesting unwrapped to one tree, with limits that guard against hostile input; names in every Mac text encoding.

**Writing and repairing**
- HFS volumes edited in place or into a new image: files and folders added, deleted, renamed, moved, locked; Finder
  info; blessing; new volumes, resizing and defragmenting; every save verified before it is kept.
- First Aid for HFS, HFS Plus and HFSX: checks by stage as Disk First Aid does, and repairs, checked live against
  Disk First Aid 8.5.5.

**Decoding**
- QuickDraw, drawing exactly what a Mac draws (Mac OS 9 or the 68k ROM, 1–32 bit screens): PICT read and written,
  QuickTime images and their codecs, MacPaint, TIFF (strips and tiles; LZW, PackBits, Deflate,
  ThunderScan, CCITT fax, JPEG, SGILog; bilevel to CMYK, YCbCr, L*a*b*, LogLuv; integer and floating-point samples);
  a SkiaSharp adapter; modern image formats through Egami.
- Icons, cursors, patterns and colour tables; sounds (MACE, IMA4, µ-law, AIFF) to WAV; text and styled text to UTF-8
  and RTF; bitmap and TrueType fonts (made loadable on request); dialogs, menus, windows and Finder windows drawn as
  the Mac drew them; DOCMaker, SimpleText and Word documents (with Word's pictures, footnotes and endnotes) and help
  pages to HTML; PDFs written out as `.pdf`; PNG or lossless WebP images.
- Code: PEF and `cfrg`, 68k applications and code resources, 68k and PowerPC disassembly to annotated listings.

**Command line** (`classicmac`)
- `info`, `list`, `unpack`, `extract`, `convert`, `disasm`, `pack`; Mac paths through any container (`ls`, `stat`,
  `cat`, `find`, `get`); `derez` and `rez`; the write commands, `check` and `repair`, `format`, `resize`, `defrag`,
  `ndif`; an MCP server and a DOS-like shell; `help` with examples for every command.

**Desktop app** (Windows, macOS, Linux)
- Browse disks, archives and files in one tree; previews of pictures, sounds, text, fonts, dialogs, menus, Finder
  windows, documents, PDFs (Windows and macOS), picture files (JPEG, PNG, GIF, BMP, WebP, TIFF, MacPaint,
  QuickTime images), sound files (WAV, System 7 sound files), font files (suitcases as their family, TrueType and OpenType as a
  drawn sample), text files without a type, code and hex; export; resource editing with undo, typed forms and
  templates; image and sound import; Save As in every wrapper; the Volume menu with First Aid, Defragment and Resize.
- File icons by type in the tree (pictures, sounds, movies, PDFs, web pages, word-processor documents, spreadsheets,
  fonts, extensions, control panels, preferences, System files, archives, disk images), from the file type or the
  name's extension; the inspector's header shows a file's own Finder icon when it has one.

**Releases**
- Self-contained downloads for Windows, macOS and Linux, and NuGet packages, built from a version tag: `ClassicMac.Formats`
  (resource forks, containers, file systems, decoders, code), `ClassicMac.Core`, `ClassicMac.Graphics` and its
  SkiaSharp adapter, and the `ClassicMac.Cli` tool.

**Since 0.1.0-beta.2: images through Egami**
- ClassicMac.Graphics depends on Egami (MIT) for the image formats that are not the Mac's own. PNG and lossless WebP
  files are written by Egami's writers (`PngEncoder` and `WebPEncoder` keep their names; the files differ byte for
  byte, the pixels do not), and ClassicMac's own VP8L encoder is gone.
- `RgbaBitmap.AsRaster()` gives an Egami `Raster<Rgba8>` over the bitmap's pixels, without copying.
- Decoding through Egami: QuickTime images in pictures and QTIF files decode `jpeg`, `png `, `gif `, `tiff`, `webp`
  and `WRLE` with no codec passed (`EgamiImageCodec`, the default), and `tga ` through Egami's TGA reader. The app
  previews every picture file Egami reads (TGA, PSD, ICO, ICNS, AVIF and others, besides JPEG, PNG, GIF, BMP, WebP
  and TIFF) and imports any of them. `RgbaBitmap.FromRaster` makes a bitmap from an Egami raster.
- **Breaking:** `TiffFile`, `TiffDecodeOptions` and ClassicMac's own TIFF reader (CCITT, SGILog, LogLuv) are gone:
  TIFF goes through Egami (`Raster.Load`, or `EgamiImageCodec` inside pictures).
- **Breaking:** the `ClassicMac.Graphics.ImageSharp` package is gone (its ImageSharp 3.1 dependency has open security
  advisories, and the fixed releases need a Six Labors licence key to build). PICT, QTIF and MacPaint load through
  Egami from ClassicMac.Graphics instead; the SkiaSharp adapter stays.
- PICT, QTIF and MacPaint as Egami formats: `EgamiContext.WithClassicMacFormats()` (or `WithPict()`,
  `WithQuickTimeImage()`, `WithMacPaint()`) registers `PictFormat`, `QuickTimeImageFormat` and `MacPaintFormat`, so
  Egami's `Raster.Load`, `Probe` and `Save` read them (and write PICT, with or without the file header);
  `PictFormatReaderOptions` and `PictFormatWriterOptions` carry the picture's options.
- Icon families (`icns`) are also exported as modern `.icns` files and cursors (`CURS`, `crsr`) as Windows `.cur`
  files, through Egami's writers: `DecodeOptions.IconFiles`, the CLI's `extract --icon-files` and the app's
  Export ▸ Icons as .icns and .cur, all off by default.
- Text no bitmap font draws: `EgamiTextFallback` draws it with TrueType and OpenType faces through Egami.Fonts
  (`EgamiTextFallback.System`: the installed fonts, Charcoal or Chicago first when present, then Verdana, Tahoma and
  Arial), and reads Mac-only TrueType from `sfnt` resources. `DecodeOptions.TextFallback` (none by default) passes one
  to pictures; the CLI's `extract` and `convert` and the app use the installed fonts by default (`--no-system-fonts`
  turns it off). The app's own Skia text fallback is gone, and TrueType file samples are drawn by Egami.
- Mac TrueType fonts through Egami.Fonts 1.7: `LoadableFont` (`DecodeOptions.LoadableFonts`) and loading come from
  Egami, so Apple bitmap-only and `'true'` fonts, Mac scripts' names and cmaps are handled there, and the app previews
  `.dfont` files. **Breaking:** `ClassicMac.Graphics.Fonts.OutlineFont`, `OutlineTable` and `LoadableFont` are gone
  (use `Egami.Fonts.Typeface` and `LoadableFont.Make`). The `sfnt` export's JSON names come from Egami (the
  typographic family and style names, `Unknown` or `Regular` when missing; null when Egami cannot read the font), and
  `loadable[]` lists Egami's entries (`sfnt version`, `cmap (3,1)`, `r
ame (Windows)`, `OS/2`, `post`).

## 0.1.0-beta.2

Since 0.1.0-beta.1:

**Previews and icons**
- PDF documents previewed in the app on Windows and macOS (Linux shows their bytes).
- Previews for picture files (JPEG, PNG, GIF, BMP, WebP, MacPaint, QuickTime images, TIFF), plain text files, WAV and
  `sfil` sounds, font suitcases and TrueType or OpenType samples.
- File icons by type in the tree; the inspector shows a file's own Finder icon when it has one.

**Formats**
- TIFF images: every compression and colour model (CCITT fax, LZW, Deflate, PackBits, JPEG, YCbCr, CMYK, Lab, float,
  SGILog), checked against libtiff's sample images and TIFFs made on Mac OS 9.
- Word: Word 98 documents verified, fast saves' formatting changes applied, and pictures, footnotes and endnotes in
  every version (HTML notes linked both ways).

**Fixes**
- Found by fuzzing (now 15 targets, the volume tools and the app's edit session among them): resizing HFS volumes
  small or large kept them valid for Disk First Aid; First Aid, resource forks, PICT patterns and TIFF no longer crash
  on damaged data; the edit session keeps resource edits across a lock or a rename to the same name.
- Huge PICT polygons and lines on small pictures draw in a fraction of the time.

**Packages**
- Six NuGet packages, each with a suffix: `ClassicMac.Formats`, `.Core`, `.Graphics`, `.Graphics.ImageSharp`,
  `.Graphics.SkiaSharp`, and the `ClassicMac.Cli` tool.

## QuickDraw.Pict (before it moved here)

ClassicMac.Graphics was QuickDraw.Pict until 2026-09-29; its history came along with it.

### 0.1.0 — 2026-09-27

First release of QuickDraw.Pict and QuickDraw.Pict.ImageSharp: PICT pictures (version 1, 2 and extended 2) decoded by
a software QuickDraw (Mac OS 9 or the 68k ROM, screen depths), `PictWriter`, QuickTime images, QTIF and MacPaint
files, icons, cursors and patterns, and the ImageSharp format plugin.
