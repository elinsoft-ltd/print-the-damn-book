using System.Buffers.Binary;
using PrintTheDamnBook.Core.Kdp;

namespace PrintTheDamnBook.Kdp.Tests;

/// <summary>Slice 48: the code points Core calls Cinzel-safe are ones both embedded Cinzel fonts really have a glyph for (read from each font's cmap), so the set cannot drift.</summary>
public class KdpCinzelCoverageTests
{
    private static readonly string[] CinzelResources = ["Fonts.CinzelDecorative-Bold.ttf", "Fonts.Cinzel-Bold.ttf"];

    [Theory]
    [InlineData("Fonts.CinzelDecorative-Bold.ttf")]
    [InlineData("Fonts.Cinzel-Bold.ttf")]
    public void Every_code_point_core_accepts_has_a_glyph_in_the_font(string resource)
    {
        var glyphs = CodePointsOf(resource);

        var missing = Enumerable.Range(0, 0x2070)
            .Where(cp => KdpCoverWording.IsCinzelSafe(char.ConvertFromUtf32(cp)) && !glyphs.Contains(cp))
            .Select(cp => $"U+{cp:X4}")
            .ToList();

        Assert.Empty(missing);
    }

    [Fact]
    public void Core_accepts_the_visible_code_points_both_fonts_share()
    {
        var shared = CodePointsOf(CinzelResources[0]);
        shared.IntersectWith(CodePointsOf(CinzelResources[1]));

        var rejected = shared
            .Where(cp => cp is >= 0x21 and < 0x2070 && cp != 0x7F && !(cp is >= 0x80 and < 0xA0) && !KdpCoverWording.IsCinzelSafe(char.ConvertFromUtf32(cp)))
            .Select(cp => $"U+{cp:X4}")
            .ToList();

        Assert.Empty(rejected);
    }

    [Fact]
    public void The_author_fit_is_measured_in_the_weight_it_is_drawn_with()
    {
        QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;
        KdpFonts.EnsureRegistered();
        const string line = "MMMMMMMMMMMM WWWWWWWWWW";
        double Narrowest(bool bold) => Enumerable.Range(1, 2000).Select(i => i / 100.0).First(w => KdpTextFit.FitsOneLine(line, "Andika", 20, w, 1, 0, false, bold));

        Assert.True(Narrowest(false) < Narrowest(true));
    }

    private static HashSet<int> CodePointsOf(string resource)
    {
        using var stream = typeof(KdpExporter).Assembly.GetManifestResourceStream(resource) ?? throw new InvalidOperationException(resource);
        using var memory = new MemoryStream();
        stream.CopyTo(memory);
        return Cmap(memory.ToArray());
    }

    private static HashSet<int> Cmap(byte[] font)
    {
        var tables = BinaryPrimitives.ReadUInt16BigEndian(font.AsSpan(4));
        var cmap = -1;
        for (var i = 0; i < tables; i++)
        {
            var record = 12 + 16 * i;
            if (System.Text.Encoding.ASCII.GetString(font, record, 4) == "cmap")
            {
                cmap = (int)BinaryPrimitives.ReadUInt32BigEndian(font.AsSpan(record + 8));
            }
        }

        Assert.True(cmap >= 0);
        var result = new HashSet<int>();
        var count = BinaryPrimitives.ReadUInt16BigEndian(font.AsSpan(cmap + 2));
        for (var i = 0; i < count; i++)
        {
            var platform = BinaryPrimitives.ReadUInt16BigEndian(font.AsSpan(cmap + 4 + 8 * i));
            var offset = cmap + (int)BinaryPrimitives.ReadUInt32BigEndian(font.AsSpan(cmap + 8 + 8 * i));
            if (platform is 0 or 3)
            {
                ReadSubtable(font, offset, result);
            }
        }

        return result;
    }

    private static void ReadSubtable(byte[] font, int at, HashSet<int> into)
    {
        var format = BinaryPrimitives.ReadUInt16BigEndian(font.AsSpan(at));
        if (format == 4)
        {
            ReadFormat4(font, at, into);
        }
        else if (format == 12)
        {
            var groups = (int)BinaryPrimitives.ReadUInt32BigEndian(font.AsSpan(at + 12));
            for (var g = 0; g < groups; g++)
            {
                var start = (int)BinaryPrimitives.ReadUInt32BigEndian(font.AsSpan(at + 16 + 12 * g));
                var end = (int)BinaryPrimitives.ReadUInt32BigEndian(font.AsSpan(at + 20 + 12 * g));
                var glyph = BinaryPrimitives.ReadUInt32BigEndian(font.AsSpan(at + 24 + 12 * g));
                for (var cp = start; cp <= end; cp++)
                {
                    if (glyph + (uint)(cp - start) != 0)
                    {
                        into.Add(cp);
                    }
                }
            }
        }
    }

    private static void ReadFormat4(byte[] font, int at, HashSet<int> into)
    {
        var segments = BinaryPrimitives.ReadUInt16BigEndian(font.AsSpan(at + 6)) / 2;
        var ends = at + 14;
        var starts = ends + 2 * segments + 2;
        var deltas = starts + 2 * segments;
        var rangeOffsets = deltas + 2 * segments;
        for (var s = 0; s < segments; s++)
        {
            var end = BinaryPrimitives.ReadUInt16BigEndian(font.AsSpan(ends + 2 * s));
            var start = BinaryPrimitives.ReadUInt16BigEndian(font.AsSpan(starts + 2 * s));
            var delta = BinaryPrimitives.ReadInt16BigEndian(font.AsSpan(deltas + 2 * s));
            var rangeOffset = BinaryPrimitives.ReadUInt16BigEndian(font.AsSpan(rangeOffsets + 2 * s));
            for (var cp = start; cp <= end && cp != 0xFFFF; cp++)
            {
                var glyph = rangeOffset == 0
                    ? (cp + delta) & 0xFFFF
                    : GlyphFromArray(font, rangeOffsets + 2 * s + rangeOffset + 2 * (cp - start), delta);
                if (glyph != 0)
                {
                    into.Add(cp);
                }
            }
        }
    }

    private static int GlyphFromArray(byte[] font, int at, short delta)
    {
        var glyph = BinaryPrimitives.ReadUInt16BigEndian(font.AsSpan(at));
        return glyph == 0 ? 0 : (glyph + delta) & 0xFFFF;
    }
}
