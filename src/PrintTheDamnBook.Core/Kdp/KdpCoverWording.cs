using PrintTheDamnBook.Core.Dino;
using PrintTheDamnBook.Core.Text;

namespace PrintTheDamnBook.Core.Kdp;

/// <summary>The words the cover adds around the pictures (Slice 36); the Kdp project only draws them. The front carries the title and, since Slice 48, the author line, both in gold; the credits are on the back.</summary>
public static class KdpCoverWording
{
    /// <summary>The front title's font for a Latin title (Slice 48; SIL OFL, linked from the App's <c>Fonts/</c>).</summary>
    public const string TitleFont = "Cinzel Decorative";

    /// <summary>The front author line's font for Latin names (Slice 48).</summary>
    public const string AuthorFont = "Cinzel";

    /// <summary>The colour of the front title and the author line, always (Slice 48).</summary>
    public const string GoldColor = "#F2C94C";

    /// <summary>The shadow colour under the front words when the saved choice gives none (Slice 48).</summary>
    public const string DefaultFrontShadow = "#2B1A05";

    /// <summary>The author line's letter-spacing, in em (Slice 48).</summary>
    public const double AuthorLetterSpacingEm = 0.1;

    /// <summary>The joiner between several author names on the front.</summary>
    public const string AuthorJoin = " & ";

    /// <summary>The code points (inclusive ranges) both Cinzel Decorative Bold and Cinzel Bold have a glyph for, read from the two fonts' cmaps; <c>KdpCinzelCoverageTests</c> checks the set against the embedded fonts.</summary>
    private static readonly (int First, int Last)[] CinzelRanges =
    [
        (0x0020, 0x007E), (0x00A1, 0x00B4), (0x00B6, 0x0107), (0x010A, 0x0113), (0x0116, 0x011B), (0x011E, 0x0123),
        (0x0126, 0x0127), (0x012A, 0x012B), (0x012E, 0x0133), (0x0136, 0x0137), (0x0139, 0x0148), (0x014A, 0x014D),
        (0x0150, 0x015B), (0x015E, 0x0167), (0x016A, 0x016B), (0x016E, 0x017E), (0x0192, 0x0192), (0x0218, 0x021B),
        (0x02C6, 0x02C7), (0x02D8, 0x02DD), (0x0326, 0x0326), (0x0394, 0x0394), (0x03A9, 0x03A9), (0x03BC, 0x03BC),
        (0x03C0, 0x03C0), (0x1E80, 0x1E85), (0x1EF2, 0x1EF3), (0x2013, 0x2014), (0x2018, 0x201A), (0x201C, 0x201E),
        (0x2020, 0x2022), (0x2026, 0x2026), (0x2030, 0x2030), (0x2039, 0x203A), (0x2044, 0x2044),
    ];

    /// <summary>
    /// The author line of the front cover (Slice 48): the book's author names in upper case joined with " &amp; "; for a retold book the reteller's name;
    /// names spelled as the language writes them (the same names as the back credit's story line). Null when the book has no author name
    /// (no credits, or a traditional tale nobody retold).
    /// </summary>
    public static string? FrontAuthorLine(DinoCredits? credits, string? language)
    {
        if (credits is null)
        {
            return null;
        }

        var code = DinoBook.Primary(language);
        var names = new List<string>();
        if (credits.Retold)
        {
            names.Add(credits.NameIn(DinoCredits.Maker, code));
        }
        else if (!credits.IsTraditional)
        {
            names.AddRange(credits.Names().Select(name => credits.NameIn(name, code)));
        }

        var spelled = names.Where(name => !string.IsNullOrWhiteSpace(name)).ToList();
        return spelled.Count == 0 ? null : string.Join(AuthorJoin, spelled).ToUpperInvariant();
    }

    /// <summary>True when every character is one both Cinzel fonts carry (<see cref="CinzelRanges"/>); other scripts, and letters the fonts lack, keep the story font.</summary>
    public static bool IsCinzelSafe(string? text)
    {
        return text is not null && text.All(c => CinzelRanges.Any(r => c >= r.First && c <= r.Last));
    }

    /// <summary>The font of the front title: Cinzel Decorative for a Latin title, else the story font (Slice 48).</summary>
    public static string TitleFontFor(string title) => IsCinzelSafe(title) ? TitleFont : StoryFont.For(title);

    /// <summary>The font of the author line: Cinzel for Latin names, else the story font (Slice 48).</summary>
    public static string AuthorFontFor(string line) => IsCinzelSafe(line) ? AuthorFont : StoryFont.For(line);

    /// <summary>The short address printed under the QR code on the Dino page, one constant for all books (Slice 46; Slice 52, owner 2026-12-09: elinsoft.co.uk/dino).</summary>
    public const string DinoShortAddress = "elinsoft.co.uk/dino";

    /// <summary>The plain page of the printed address, what a QR code opens when it is given no tracked link (<see cref="KdpTrackedLink"/> is what a built book uses).</summary>
    public const string DinoPageUrl = "https://" + DinoShortAddress;

    /// <summary>The line next to the QR code, on the back cover and on the last interior page (one text for both, <see cref="KdpFrontMatterWording.DinoLine"/>).</summary>
    public static string DinoLine => KdpFrontMatterWording.DinoLine;
}
