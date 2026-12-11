# Lossless WebP

The image files ClassicMac writes in place of PNG when asked: WebP's lossless form (VP8L), whose pixels are exact as
PNG's and whose files are usually smaller. WebP is Google's format, specified in RFC 9649; no Mac software of the time
reads it. ClassicMac writes it; it does not read it.

| | |
| --- | --- |
| Identified by | `.webp` files from the image decoders and document converters, when `DecodeOptions.ImageEncoder` is `WebPEncoder` (the CLI's `--image-format webp`); `RIFF` … `WEBP` `VP8L` at the start |
| ClassicMac | Writes; `ClassicMac.Resources.Decoders.Images.WebPEncoder`, through Egami's WebP writer |
| Verified against | ImageSharp's and libwebp's decoders (the latter through SkiaSharp): every test image read back pixel for pixel |
| Sources | RFC 9649, *WebP Image Format* (Google): the RIFF container and the VP8L bit stream |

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

The file is a RIFF container of one chunk [Author: RFC 9649 §2]:

| Offset | Size | Field | Notes |
| --- | --- | --- | --- |
| +$00 | 4 | `RIFF` | |
| +$04 | 4 | File size | `u32` little-endian: the bytes after this field |
| +$08 | 4 | `WEBP` | |
| +$0C | 4 | `VP8L` | The chunk's tag |
| +$10 | 4 | Chunk size | `u32` little-endian: the VP8L data's length, without the pad byte |
| +$14 | n | VP8L data | §1.1; a zero byte follows when n is odd |

### 1.1 The VP8L bit stream

Bits are read least significant first [Author: RFC 9649 §3]:

| Bits | Field | Notes |
| --- | --- | --- |
| 8 | Signature | $2F |
| 14 | Width − 1 | Sides of 1 to 16,384 pixels |
| 14 | Height − 1 | |
| 1 | Alpha used | A hint only |
| 3 | Version | 0 |
| … | Transforms | Each: 1 (present), its 2-bit type and its data; then 0 |
| … | The image | An entropy-coded image of the pixels after the transforms [Author: RFC 9649 §5] |

## 2. Reading

None: ClassicMac does not read WebP.

## 3. Writing

ClassicMac hands the RGBA pixels to Egami's lossless WebP writer (`WebpFormat.Info` with
`WebpWriterOptions { Lossless = true }`, effort 4) and keeps what it writes [ClassicMac]. With no metadata on the raster
the file is the simple form of §1: one `VP8L` chunk. Which transforms, prefix codes, backward references and colour
cache the writer chooses is Egami's (its own documentation, `docs/articles/formats/webp.md`); every pixel, colours under
full transparency included, decodes back exactly.

## 4. Variants

ClassicMac writes only the lossless form; not lossy VP8, the extended `VP8X` container or animation.

## 5. ClassicMac

- `WebPEncoder.Instance` is an `IImageEncoder` (`Name` `webp`, `Extension` `.webp`) for `DecodeOptions.ImageEncoder`,
  PNG being the default. The CLI's `extract` and `convert` take `--image-format png|webp`; the app's exports follow
  Export ▸ Images as WebP (kept between sessions; previews are drawn as before). [ClassicMac]
- A side over 16,384 pixels, which VP8L cannot hold, is refused (`ArgumentOutOfRangeException`). [ClassicMac]

## 6. Diagnostics

None: the encoder throws on a size it cannot hold.

## 7. Verification

- `tests/ClassicMac.Graphics.Tests/WebPEncoderTests.cs`: noise, gradients, flat areas, transparency, repeated
  patterns (smaller than the PNG), and sides of 1 and odd sizes, each decoded by ImageSharp and by libwebp (SkiaSharp)
  back to the same pixels; the sizes refused.
- The decoders' goldens (`tests/ClassicMac.Resources.Decoders.Tests/Golden/`) pin images by their decoded pixels, so a
  change of encoder shows only if a pixel changes.
- `tests/ClassicMac.Cli.Tests/ExtractTests.cs`, `Image_format_webp_writes_lossless_WebP`; the app's
  `ExportFormatTests` (the menu choice kept, Extract All writing WebP).

## 8. Not covered

- Reading WebP (Egami reads it; ClassicMac has no use for it).

## 9. References

1. J. Zern, P. Massimino, J. Alakuijala, RFC 9649, *WebP Image Format*, 2024.
2. Egami (MIT), <https://github.com/inexin/Egami>: the writer ClassicMac uses.
