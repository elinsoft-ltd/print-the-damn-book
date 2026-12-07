using PrintTheDamnBook.Core.Kdp;
using PrintTheDamnBook.Core.Kdp.Styling;
using PrintTheDamnBook.Core.Layout;
using PrintTheDamnBook.Kdp.Styling;
using QuestPDF.Drawing.Exceptions;
using QuestPDF.Fluent;
using QuestPDF.Infrastructure;

namespace PrintTheDamnBook.Kdp;

/// <summary>
/// Measures whether words fit their box, and sets them. Story text is always one size (<see cref="KdpTrim.StoryTextPt"/>, Slice 42) and its lines wrap; nothing here
/// picks or shrinks a size. QuestPDF has no measuring call, so the words are set in a one-page document of the box's size with
/// <c>ShowEntire</c>, which throws when they overflow; <see cref="Fits"/> then answers false and the build reports an error for that page. The drawing (<c>KdpInteriorDocument.StoryText</c>)
/// uses <c>StopPaging</c> instead, so an overflowing page is still written, with its words clipped at the box edge (they are centred vertically, so the clip can fall at the top and the bottom). Both
/// use the same page size, box, font, size and line height, so they wrap alike and "does not fit" in the probe means "runs past the box" in the drawing.
/// </summary>
internal static class KdpTextFit
{
    private const double ProbePt = 100;
    private const string ProbeText = "Ag";
    private const double ProbeMinPt = 50;
    private const double ProbeMaxPt = 400;
    private const int ProbeSteps = 14;

    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, double> LineHeightsAtProbe = new(StringComparer.Ordinal);

    public static bool Fits(string text, string family, double pt, RectD boxInches, bool rightToLeft)
    {
        return Fits(boxInches, [text], family, pt, rightToLeft);
    }

    /// <summary>The height the words really take: the smallest whole number of lines (plus a little slack) whose box they fit, at most <paramref name="maxHeightInches"/>.</summary>
    internal static double TightHeightInches(string text, string family, double pt, double widthInches, double maxHeightInches, bool rightToLeft)
    {
        double lineHeightPt;
        try
        {
            lineHeightPt = LineHeightPt(family, pt);
        }
        catch (InvalidOperationException)
        {
            return maxHeightInches;
        }

        var lineInches = lineHeightPt / KdpTrim.PointsPerInch;
        for (var lines = 1; lines * lineInches < maxHeightInches; lines++)
        {
            var height = lines * lineInches + TightSlackInches;
            if (Fits(new RectD(0, 0, widthInches, height), [text], family, pt, rightToLeft))
            {
                return height;
            }
        }

        return maxHeightInches;
    }

    /// <summary>The height of the lines the words really take at their wrapped line count, with no slack; null when the font probe fails or the words need more than <paramref name="maxHeightInches"/>.</summary>
    internal static double? WrappedLinesHeightInches(string text, string family, double pt, double widthInches, double maxHeightInches, bool rightToLeft)
    {
        double lineInches;
        try
        {
            lineInches = LineHeightPt(family, pt) / KdpTrim.PointsPerInch;
        }
        catch (InvalidOperationException)
        {
            return null;
        }

        for (var lines = 1; lines * lineInches < maxHeightInches; lines++)
        {
            if (Fits(new RectD(0, 0, widthInches, lines * lineInches + TightSlackInches), [text], family, pt, rightToLeft))
            {
                return lines * lineInches;
            }
        }

        return null;
    }

    private const double TightSlackInches = 0.04;

    /// <summary>The height one line of <paramref name="pt"/> takes in the page's line height, measured once per font with the same engine (QuestPDF has no measuring call): the smallest box a probe line fits, scaled.</summary>
    internal static double LineHeightPt(string family, double pt)
    {
        var atProbe = LineHeightsAtProbe.GetOrAdd(family, MeasureProbeLine);
        return atProbe * pt / ProbePt;
    }

    /// <summary>Measures a font's line height; throws <see cref="InvalidOperationException"/> when even the largest probe box does not hold a line (a missing font), so a failed probe is never cached or taken for a measurement.</summary>
    private static double MeasureProbeLine(string family)
    {
        KdpFonts.EnsureRegistered();
        double low = ProbeMinPt;
        double high = ProbeMaxPt;
        var largest = new RectD(0, 0, KdpTrim.TrimInches, high / KdpTrim.PointsPerInch);
        var measurable = false;
        try
        {
            measurable = Fits(largest, [ProbeText], family, ProbePt, false);
        }
        catch (DocumentDrawingException)
        {
        }

        if (!measurable)
        {
            throw new InvalidOperationException($"The line height of font '{family}' could not be measured.");
        }

        for (var step = 0; step < ProbeSteps; step++)
        {
            var middle = (low + high) / 2;
            var box = new RectD(0, 0, KdpTrim.TrimInches, middle / KdpTrim.PointsPerInch);
            if (Fits(box, [ProbeText], family, ProbePt, false))
            {
                high = middle;
            }
            else
            {
                low = middle;
            }
        }

        return high;
    }

    /// <summary>Whether a styled story page (the real runs: sizes, bold, paragraph gaps) fits its box (Slice 46); measured with the same composer the drawing uses.</summary>
    public static bool Fits(StyledPage page, string family, RectD boxInches, bool rightToLeft)
    {
        return Fits(boxInches, [words => KdpStyledText.Words(words, page, family, rightToLeft)]);
    }

    private static bool Fits(RectD boxInches, IReadOnlyList<string> texts, string family, double pt, bool rightToLeft)
    {
        return Fits(boxInches, texts.Select<string, Action<IContainer>>(text => words => Words(words, text, family, pt, rightToLeft)).ToList());
    }

    /// <summary>Each content is set in the box on a page of its own; all must fit.</summary>
    private static bool Fits(RectD boxInches, IReadOnlyList<Action<IContainer>> contents)
    {
        var document = Document.Create(container =>
        {
            foreach (var content in contents)
            {
                container.Page(page =>
                {
                    page.Size((float)KdpTrim.PageWidthInches, (float)KdpTrim.PageHeightInches, Unit.Inch);
                    page.Margin(0);
                    page.Content().Element(body => KdpInteriorDocument.InBox(body, boxInches).AlignMiddle().ShowEntire().Element(content));
                });
            }
        });

        try
        {
            document.GeneratePdf(Stream.Null);
            return true;
        }
        catch (DocumentLayoutException)
        {
            return false;
        }
    }

    /// <summary>
    /// Whether the words fit on one line of a box <paramref name="widthInches"/> wide and <paramref name="heightInches"/> tall at <paramref name="pt"/>, set bold with
    /// <paramref name="letterSpacingEm"/> between the letters (the front author line, Slice 47), in the weight it is drawn with (<paramref name="bold"/>); the box must also hold one line's height.
    /// </summary>
    internal static bool FitsOneLine(string text, string family, double pt, double widthInches, double heightInches, double letterSpacingEm, bool rightToLeft, bool bold)
    {
        double lineInches;
        try
        {
            lineInches = LineHeightPt(family, pt) / KdpTrim.PointsPerInch;
        }
        catch (InvalidOperationException)
        {
            return false;
        }

        if (lineInches > heightInches)
        {
            return false;
        }

        var oneLine = new RectD(0, 0, widthInches, lineInches + TightSlackInches);
        return Fits(oneLine, [words => Words(words, text, family, pt, rightToLeft, null, bold, letterSpacingEm)]);
    }

    /// <summary>The words as the page sets them: centred, the story font and ink, the page line height; optionally bold and letter-spaced (<paramref name="letterSpacingEm"/> in em, Slice 47).</summary>
    public static void Words(IContainer body, string text, string family, double pt, bool rightToLeft, string? color = null, bool bold = false, double letterSpacingEm = 0)
    {
        (rightToLeft ? body.ContentFromRightToLeft() : body).Text(t =>
        {
            t.AlignCenter();
            t.DefaultTextStyle(s =>
            {
                s = s.FontFamily(family).FontSize((float)pt).LineHeight((float)StoryTextLayout.PageLineHeight).FontColor(color ?? KdpInteriorDocument.Ink);
                s = bold ? s.Bold() : s;
                return letterSpacingEm > 0 ? s.LetterSpacing((float)letterSpacingEm) : s;
            });
            if (letterSpacingEm > 0 && text.Length > 1)
            {
                // The spacing is added after every glyph, the last included; the last glyph is its own span without it so the line is as wide as its ink and centres on it.
                t.Span(text[..^1]);
                t.Span(text[^1..]).LetterSpacing(0);
                return;
            }

            t.Span(text);
        });
    }
}
