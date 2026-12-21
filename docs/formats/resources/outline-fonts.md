# Outline fonts (sfnt)

An `'sfnt'` resource is a TrueType font file's bytes: an offset table, a table directory, then the tables. Mac OS 7
and later keep TrueType fonts this way in the System file and font suitcases; a family record
([font-families.md](font-families.md)) refers to one with an association of size 0. ClassicMac exports the data
unchanged as a `.ttf` file with a JSON summary of the directory and the names; Egami.Fonts reads the font itself
(also from a `.dfont` file or a suitcase's resource fork) and makes it loadable.

| | |
| --- | --- |
| Identified by | Resource type `'sfnt'`; the first four bytes $00010000 or `'true'` (TrueType), `'typ1'` (PostScript) |
| ClassicMac | Exports through `ClassicMac.Resources.Decoders.Fonts` (`font.outline`); loading and making loadable are Egami.Fonts' (`Typeface`, `LoadableFont`) |
| Verified against | Nothing yet |
| Sources | Apple's *TrueType Reference Manual*; the Mac OS 9.0 Font Manager, traced in disassembly |

Contents

1. [Layout](#1-layout)
2. [Reading](#2-reading)
3. [Writing](#3-writing)
4. [Variants](#4-variants)
5. [ClassicMac](#5-classicmac)
6. [Diagnostics](#6-diagnostics)
7. [Verification](#7-verification)
8. [Not covered](#8-not-covered)
9. [References](#9-references)

## 1. Layout

### 1.1 Offset table

| Offset | Size | Field | Notes |
| --- | --- | --- | --- |
| +$00 | 4 | version | $00010000 or `'true'` for TrueType outlines; `'typ1'` for PostScript Type 1 |
| +$04 | 2 | numTables | `u16` |
| +$06 | 2 | searchRange | `u16` |
| +$08 | 2 | entrySelector | `u16` |
| +$0A | 2 | rangeShift | `u16` |
| +$0C | 16 × numTables | table directory | §1.2 |

[Doc: *TrueType Reference Manual*]

### 1.2 Table directory entry

| Offset | Size | Field | Notes |
| --- | --- | --- | --- |
| +$00 | 4 | tag | |
| +$04 | 4 | checksum | `u32` |
| +$08 | 4 | offset | `u32`, from the start of the font |
| +$0C | 4 | length | `u32` |

[Doc: *TrueType Reference Manual*]

### 1.3 The name table

| Offset | Size | Field | Notes |
| --- | --- | --- | --- |
| +$00 | 2 | format | `u16` |
| +$02 | 2 | count | `u16`: name records |
| +$04 | 2 | stringOffset | `u16`: of the strings, from the table's start |
| +$06 | 12 × count | name records | Each `u16` platform, encoding, language, name ID, length, offset (from stringOffset) |

Name IDs 1, 2 and 4 are the family, subfamily and full names [Doc: *TrueType Reference Manual*].

## 2. Reading

1. Mac OS 9 picks the scaler by the first four bytes, $00010000 counting as `'true'` [Code].
2. Its only scaler takes `'true'` fonts and Apple's own `'mor0'`, `$A5kbd` and `$A5lst` fonts (the System file's
   .Keyboard and .Last Resort), a `bhed` table in place of `head`, and bitmap-only fonts [Code].
3. PostScript `'typ1'` fonts need ATM [Code].

## 3. Writing

### 3.1 Making a font loadable

Windows' and other modern loaders require what Mac TrueType fonts often lack. Made loadable, a TrueType font gets it,
from what it has, as the OpenType specification describes each table [Doc: OpenType], every other table kept
(ClassicMac asks Egami.Fonts' `LoadableFont.Make` for it; Egami.Fonts also adds a (3, 10) subtable for characters beyond
the Basic Multilingual Plane, and reads Apple's `bhed` and `bdat`/`bloc` as `head`, `EBDT` and `EBLC`) [ClassicMac]:

1. **Version**: the sfnt version $00010000 (the Mac's `'true'` is not taken).
2. **`cmap`**: with no Windows Unicode subtable (3, 1 or 3, 10), a (3, 1) record is added: on the font's Unicode
   subtable (platform 0) when it has one, else on a new format 4 subtable made from the Macintosh one (platform 1,
   formats 0, 6 or 4; its encoding ID the Mac script), each code read as its character in that script's encoding (a code
   that is no character, or a control character, left out). The format 4 subtable has a segment for each run of
   consecutive characters with consecutive glyphs (idDelta only), then $FFFF.
3. **`name`**: Windows records (the encoding and language of the Windows ones the font has; else Unicode, US English,
   3, 1, $0409) for each name the font has that they lack, as UTF-16. Missing names are made: style (2) "Regular"; full
   name (4) the family and style ("Family Style", the family alone for Regular); version (5) "Version *x.yyy*" from
   `head`'s fontRevision; unique name (3) "*full name*: *version*"; PostScript name (6) the family and style joined by a
   hyphen, printable ASCII without spaces or `[](){}<>/%`, at most 63 characters.
4. **`OS/2`** (version 1), when missing: xAvgCharWidth the average of the glyphs' non-zero advances (`hmtx`); weight
   700 for a bold `macStyle`, else 400; width 5; fsType 0 (installable); sub- and superscript sizes 0.65 × 0.6 em,
   offsets 0.075 and 0.35 em; strikeout 0.05 em at 0.26 em; panose 0; the Unicode ranges of the characters mapped;
   vendor four spaces; fsSelection italic, bold, or regular from `macStyle`; the first and last characters mapped; typo
   ascender, descender and line gap from `hhea`; Windows ascent and descent covering `head`'s bounds and `hhea`'s; code
   pages Latin 1 (with Basic Latin) and Macintosh.
5. **`post`** (version 3, no glyph names), when missing: upright, the underline at −0.1 em, 0.05 em thick, fixed pitch
   when every advance is the same.
6. The file again: the tables in tag order, 4-byte aligned, each with its checksum, the offset table's searchRange,
   entrySelector and rangeShift, and `head`'s checkSumAdjustment so the file sums to $B1B0AFBA.

[Verified: Windows' GDI (`AddFontMemResourceEx`) refuses 30 of the 60 TrueType fonts of Mac OS 9.0's Fonts folder as
they are, and loads all 60 made loadable. Its strictest needs are the unique name (3) and the version]. A font that
lacks none of these, or is not TrueType, is left as it is.

## 4. Variants

- TrueType (`'true'`, $00010000) and PostScript Type 1 (`'typ1'`) data share the container (§1) [Doc].
- Apple's own version tags and the `bhed` table, which Mac OS 9's scaler accepts: §2 step 2.

## 5. ClassicMac

- An `'sfnt'` under 12 bytes is refused (`font.undecodable`). Directory entries past the data, and tables that run
  past it, are reported (`font.short`). The directory is read by ClassicMac itself, whether or not the font loads.
  [ClassicMac]
- It is TrueType when the version is $00010000 or `'true'` and it has a `glyf` table. [ClassicMac]
- The names come from Egami.Fonts, which reads the `name` table in every platform and Mac script: the typographic family
  and subfamily (IDs 16 and 17, else 1 and 2) and the full name (4), `Unknown` and `Regular` when the font has none.
  They are null when Egami.Fonts cannot read the font (no glyph data, a Type 1 `'typ1'` sfnt, damage). [ClassicMac]
- The export (`font.outline`, decoder version 1): `.ttf`, the data unchanged (`.sfnt` when it is not TrueType); `.json`
  with `version`, `trueType`, `familyName`, `subfamilyName`, `fullName`, `tables[]` (`tag`, `offset`, `length`).
  [ClassicMac]
- With `DecodeOptions.LoadableFonts` (off by default; the CLI's `extract --loadable-fonts`, the app's Export ▸ Loadable
  Fonts) a TrueType font's `.ttf` is
  made loadable (§3.1, Egami.Fonts' `LoadableFont.Make`), and the JSON gains `loadable[]`, what Egami reports it
  added (`sfnt version`, `cmap (3,1)`, `name (Windows)`, `OS/2`, `post`; none when the font lacked nothing, and then
  the data is left as it is). The JSON's tables are the font's own. A TrueType font Egami.Fonts cannot read is
  exported as it is, with `font.unreadable`. [ClassicMac]

## 6. Diagnostics

| Code | Severity | When | ClassicMac does | The Mac does |
| --- | --- | --- | --- | --- |
| `font.short` | Warning | The table directory runs past the data, or a table does | Reads the entries that fit; the names only from a whole `name` table | Not traced |
| `font.undecodable` | Warning | The data is under 12 bytes | Exports the resource raw | Not traced |
| `font.unreadable` | Warning | `LoadableFonts` is on and Egami.Fonts cannot read the TrueType font | Exports the data as it is, with no `loadable[]` | Not traced |

## 7. Verification

- `tests/ClassicMac.Resources.Decoders.Tests/OutlineFontDecoderTests.cs`: the tables and names of a font built by
  `TrueTypeBuilder`; a font with no glyph data (`FontBuilder.Sfnt`) exported with its tables and no names, and with
  `font.unreadable` when asked to be made loadable; `font.short`; `font.undecodable`.
- Golden output `sfnt-1024.json` in `tests/ClassicMac.Resources.Decoders.Tests/Golden` (`GoldenFixtures`).
- The conversion itself (§3.1: what is added and its content, the checksums, names made, Apple's partial Windows names
  and `'true'` version, GDI loading the result) is tested in Egami.Fonts.
- `tests/ClassicMac.Resources.Decoders.Tests/LoadableFontDecoderTests.cs`: the option on and off; and, with
  `CLASSICMAC_MAC_FONTS` naming a folder of font suitcases (raw resource forks, never committed), every TrueType font
  loading in GDI made loadable. `tests/ClassicMac.Cli.Tests/ExtractTests.cs`, `Loadable_fonts_adds_what_modern_systems_need`.
- `tests/ClassicMac.App.Tests/SoundFontFileTests.cs`, `A_dfont_file_previews_a_sample`: a `.dfont` file (a resource fork in
  the data fork) built from a `TrueTypeBuilder` font previews as a sample drawn by Egami.Fonts.

## 8. Not covered

- Drawing with outline fonts: the renderer approximates text without a bitmap strike
  ([quickdraw.md §2.22](../graphics/quickdraw.md#222-drawing-text)).
- Checking table checksums when reading.
- Making PostScript Type 1 (`'typ1'`) or bitmap-only (`bhed`) sfnts loadable in the export (Egami.Fonts can); only a
  TrueType font with a `glyf` table is.

## 9. References

1. Apple, *TrueType Reference Manual*: the offset table, the table directory and the `name` table.
2. Microsoft, *OpenType specification*: `cmap` format 4, `name` IDs, `OS/2`, `post` and the checksums, as modern loaders
   read them (§3.1).
