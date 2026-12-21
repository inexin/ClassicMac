using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ClassicMac.Core;

namespace ClassicMac.Resources.Decoders.Fonts;

/// <summary>A table of an <c>'sfnt'</c>: its tag, and where it is.</summary>
internal readonly record struct SfntTable(FourCC Tag, uint Offset, uint Length);

/// <summary>
/// An <c>'sfnt'</c> resource's offset table and table directory (docs/formats/resources/outline-fonts.md §1), read for the
/// export's JSON summary. The font itself is loaded by Egami.Fonts.
/// </summary>
internal sealed class SfntDirectory
{
    private static readonly FourCC True = FourCC.FromString("true");
    private static readonly FourCC Glyf = FourCC.FromString("glyf");

    /// <summary>The sfnt version: $00010000 or <c>'true'</c> for TrueType outlines, <c>'typ1'</c> for PostScript Type 1.</summary>
    public FourCC Version { get; private init; }

    /// <summary>The tables, as the directory lists them.</summary>
    public IReadOnlyList<SfntTable> Tables { get; private init; } = [];

    /// <summary>Whether it holds TrueType outlines (version $00010000 or <c>'true'</c>) and a <c>glyf</c> table.</summary>
    public bool IsTrueType => (Version.Value == 0x00010000 || Version == True) && Tables.Any(t => t.Tag == Glyf);

    /// <summary>
    /// Reads the offset table and the table directory. A directory entry or a table past the data is reported
    /// (<c>font.short</c>). Throws <see cref="InvalidDataException"/> under 12 bytes.
    /// </summary>
    public static SfntDirectory Read(ReadOnlyMemory<byte> data, ICollection<Diagnostic>? diagnostics = null)
    {
        var reader = new BigEndianReader(data);
        if (reader.Length < 12)
        {
            throw new InvalidDataException($"An sfnt needs a 12-byte offset table; this is {reader.Length} bytes.");
        }

        var count = reader.ReadUInt16At(4);
        var tables = new List<SfntTable>();
        var shortData = false;
        for (var i = 0; i < count; i++)
        {
            var at = 12 + 16 * i;
            if (at > reader.Length - 16)
            {
                shortData = true;
                break;
            }

            var table = new SfntTable(new FourCC(reader.ReadUInt32At(at)), reader.ReadUInt32At(at + 8), reader.ReadUInt32At(at + 12));
            shortData |= table.Offset + (long)table.Length > reader.Length;
            tables.Add(table);
        }

        if (shortData)
        {
            diagnostics?.Add(new Diagnostic(DiagnosticSeverity.Warning, "font.short", "The sfnt's table directory points past its data."));
        }

        return new SfntDirectory { Version = new FourCC(reader.ReadUInt32At(0)), Tables = tables };
    }
}
