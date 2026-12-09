using System.Globalization;
using System.Text;
using PrintTheDamnBook.Core.Dino;

namespace PrintTheDamnBook.Core.Kdp;

/// <summary>
/// The link the paperback's QR codes open (Slice 52): a go.elinsoft campaign link in the books category whose slug follows the Worker's pattern
/// <c>&lt;channel&gt;-&lt;audience&gt;-&lt;lang&gt;-&lt;yymm&gt;</c> (each part <c>a-z0-9</c>, at most 64 characters), so a scan is counted for this book, language and month.
/// A pure function of the title, the book id, the language and the paperback's month; the Kdp project only draws the PNG of the URL.
/// </summary>
public static class KdpTrackedLink
{
    public const string Host = "https://go.elinsoft.co.uk/";
    public const string Target = "books";
    public const string Channel = "paperback";
    public const string Query = "?q=1";
    public const int MaxSlugLength = 64;
    public const int MinNameLength = 3;
    /// <summary>
    /// The longest name part, for a title and for an id alike. With a two-letter language the whole link
    /// <c>https://go.elinsoft.co.uk/books/paperback-&lt;name&gt;-&lt;lang&gt;-&lt;yymm&gt;?q=1</c> is then at most 84 bytes, which is QR version 5 at ECC M
    /// (84 bytes of byte-mode data), so the code stays as coarse as the owner's normal links in its fixed box.
    /// </summary>
    public const int MaxNameLength = 30;
    public const int MaxLinkLength = 84;
    public const int MaxLanguageLength = 8;
    private const string NoLanguage = "und";
    private const string NoName = "book";

    /// <summary>The URL, e.g. <c>https://go.elinsoft.co.uk/books/paperback-happybirthdayseagull-en-2612?q=1</c>.</summary>
    public static string For(string title, string bookId, string? language, DateOnly month) => Host + Target + "/" + Slug(title, bookId, language, month) + Query;

    /// <summary>The slug alone (no query): channel, the book's name as one part, language, yymm.</summary>
    public static string Slug(string title, string bookId, string? language, DateOnly month)
    {
        var lang = LanguagePart(language);
        lang = lang.Length > MaxLanguageLength ? lang[..MaxLanguageLength] : lang;
        var yymm = month.ToString("yyMM", CultureInfo.InvariantCulture);
        var rest = 1 + lang.Length + 1 + yymm.Length;
        var slugRoom = MaxSlugLength - (Channel.Length + 1) - rest;
        var linkRoom = MaxLinkLength - (Host.Length + Target.Length + 1 + Channel.Length + 1 + rest + Query.Length);
        var room = Math.Max(1, Math.Min(MaxNameLength, Math.Min(slugRoom, linkRoom)));
        var name = NameFor(title, bookId);
        return $"{Channel}-{(name.Length > room ? name[..room] : name)}-{lang}-{yymm}";
    }

    /// <summary>The title lower-cased to <c>a-z0-9</c> (accents folded); when under <see cref="MinNameLength"/> characters remain, the book id lower-cased to <c>a-z0-9</c> (hyphens dropped); either name is cut to <see cref="MaxNameLength"/> in <see cref="Slug"/>.</summary>
    private static string NameFor(string title, string bookId)
    {
        var name = Fold(title);
        if (name.Length >= MinNameLength)
        {
            return name;
        }

        var fromId = Fold(bookId);
        return fromId.Length >= MinNameLength ? fromId : NoName;
    }

    private static string Fold(string? text)
    {
        var result = new StringBuilder();
        foreach (var c in (text ?? "").Normalize(NormalizationForm.FormD))
        {
            var lower = char.ToLowerInvariant(c);
            if (Transliterations.TryGetValue(lower, out var latin))
            {
                result.Append(latin);
            }
            else if (lower is (>= 'a' and <= 'z') or (>= '0' and <= '9'))
            {
                result.Append(lower);
            }
        }

        return result.ToString();
    }

    /// <summary>Latin letters with no canonical decomposition, so FormD leaves them whole; spelled the usual way (lower-case keys cover the upper-case forms).</summary>
    private static readonly Dictionary<char, string> Transliterations = new()
    {
        ['ø'] = "o",
        ['æ'] = "ae",
        ['œ'] = "oe",
        ['ß'] = "ss",
        ['ł'] = "l",
        ['đ'] = "d",
        ['þ'] = "th",
    };

    private static string LanguagePart(string? language)
    {
        var code = Fold(DinoBook.Primary(language));
        return code.Length == 0 ? NoLanguage : code;
    }
}
