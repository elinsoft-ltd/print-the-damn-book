using PrintTheDamnBook.Core.Dino;
using PrintTheDamnBook.Core.Kdp;
using PrintTheDamnBook.Kdp.Cover;
using UglyToad.PdfPig;
using UglyToad.PdfPig.Graphics.Colors;

namespace PrintTheDamnBook.Kdp.Tests;

/// <summary>Slice 48: the gold title in Cinzel Decorative Bold and the author's name in letter-spaced Cinzel Bold on the front cover.</summary>
public class KdpGoldFrontCoverTests
{
    private static readonly DinoCredits Credits = new("Ann Author", false, "Ashkan Sirous", 2026, 11);

    private static KdpCoverInput Input(string title = "Freddy and the Test", DinoCredits? credits = null, KdpBookSettings? settings = null) =>
        new(title, "en", credits ?? Credits, SyntheticBook.Picture(1), SyntheticBook.Picture(2), 24, Settings: settings);

    [Fact]
    public void The_cover_pdf_embeds_every_font_including_both_cinzel_files()
    {
        var result = KdpCover.Build(Input());

        Assert.True(result.Fonts.AllEmbedded, string.Join(", ", result.Fonts.Names));
        Assert.Contains(result.Fonts.Names, n => n.Contains("CinzelDecorative", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(result.Fonts.Names, n => n.Contains("Cinzel", StringComparison.OrdinalIgnoreCase) && !n.Contains("Decorative", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void The_front_words_are_drawn_in_gold_and_the_cinzel_fonts()
    {
        var result = KdpCover.Build(Input());

        using var pdf = PdfDocument.Open(result.Pdf);
        var letters = pdf.GetPage(1).Letters;
        var title = letters.Where(l => l.FontName?.Contains("CinzelDecorative", StringComparison.OrdinalIgnoreCase) == true && !string.IsNullOrWhiteSpace(l.Value)).ToList();
        var author = letters.Where(l => l.FontName?.Contains("Cinzel", StringComparison.OrdinalIgnoreCase) == true && l.FontName?.Contains("Decorative", StringComparison.OrdinalIgnoreCase) != true && !string.IsNullOrWhiteSpace(l.Value)).ToList();
        Assert.Equal("FreddyandtheTest".Length, title.Count);
        Assert.Equal("ANNAUTHOR".Length, author.Count);
        Assert.All(title.Concat(author), l => Assert.Equal(GoldRgb, Rgb(l.Color)));
    }

    [Fact]
    public void The_author_line_appears_once_in_the_text_layer_in_capitals()
    {
        var result = KdpCover.Build(Input());

        using var pdf = PdfDocument.Open(result.Pdf);
        var text = string.Join(' ', pdf.GetPage(1).GetWords().Select(w => w.Text));
        Assert.Equal(1, Count(text, "ANN"));
        Assert.Equal(1, Count(text, "AUTHOR"));
        Assert.Equal(1, Count(text, "Freddy"));
    }

    [Fact]
    public void A_saved_front_text_colour_is_ignored_and_its_shadow_colour_is_kept()
    {
        var settings = KdpBookSettings.Empty.WithCoverText(KdpPictureKeys.Front, new KdpCoverText(new KdpTextBox(0.1, 0.1, 0.8, 0.3), "#FF0000", "#102030", 0));

        var result = KdpCover.Build(Input(settings: settings));

        using var pdf = PdfDocument.Open(result.Pdf);
        var title = pdf.GetPage(1).Letters.Where(l => l.FontName?.Contains("CinzelDecorative", StringComparison.OrdinalIgnoreCase) == true && !string.IsNullOrWhiteSpace(l.Value));
        Assert.All(title, l => Assert.Equal(GoldRgb, Rgb(l.Color)));
    }

    [Fact]
    public void A_saved_author_box_is_used_and_named_in_the_report_facts()
    {
        var settings = KdpBookSettings.Empty.WithFrontAuthor(new KdpTextBox(0.1, 0.7, 0.8, 0.1), 0);

        var result = KdpCover.Build(Input(settings: settings));

        Assert.Contains(result.Facts!, f => f.StartsWith("Front author line: ANN AUTHOR", StringComparison.Ordinal) && f.Contains("saved by the crop agent", StringComparison.Ordinal));
    }

    [Fact]
    public void Without_a_saved_author_box_the_bottom_band_is_used_and_named_in_the_report_facts()
    {
        var result = KdpCover.Build(Input());

        Assert.Contains(result.Facts!, f => f.StartsWith("Front author line: ANN AUTHOR", StringComparison.Ordinal) && f.Contains("bottom band", StringComparison.Ordinal));
    }

    [Fact]
    public void An_author_box_over_the_title_falls_back_to_the_bottom_band_and_says_so()
    {
        var settings = KdpBookSettings.Empty
            .WithCoverText(KdpPictureKeys.Front, new KdpCoverText(new KdpTextBox(0.1, 0.1, 0.8, 0.3), "#FFFFFF", "#000000", 0))
            .WithFrontAuthor(new KdpTextBox(0.1, 0.1, 0.8, 0.3), 0);

        var result = KdpCover.Build(Input(settings: settings));

        Assert.Contains(result.Warnings, w => w.Contains("author box saved for the front cover", StringComparison.Ordinal));
        Assert.Contains(result.Facts!, f => f.Contains("bottom band", StringComparison.Ordinal));
    }

    [Fact]
    public void A_saved_title_box_over_the_bottom_band_moves_the_author_line_to_the_top_band()
    {
        var settings = KdpBookSettings.Empty.WithCoverText(KdpPictureKeys.Front, new KdpCoverText(new KdpTextBox(0.1, 0.8, 0.8, 0.15), "#FFFFFF", "#000000", 0));

        var result = KdpCover.Build(Input(settings: settings));

        Assert.Contains(result.Facts!, f => f.StartsWith("Front author line: ANN AUTHOR", StringComparison.Ordinal) && f.Contains("top band", StringComparison.Ordinal));
        Assert.DoesNotContain(result.Warnings, w => w.Contains("title meets the author line", StringComparison.Ordinal));
    }

    [Fact]
    public void A_title_cinzel_cannot_set_is_named_in_the_report_facts()
    {
        var result = KdpCover.Build(Input("Café Ünïcode ✓"));

        Assert.Contains(result.Facts!, f => f.Contains("Front title set in", StringComparison.Ordinal) && f.Contains("Cinzel lacks", StringComparison.Ordinal));
    }

    [Fact]
    public void A_book_with_no_author_name_has_no_author_line_and_a_warning()
    {
        var traditional = new DinoCredits("traditional", false, "Ashkan Sirous", 2026, 11);

        var result = KdpCover.Build(Input(credits: traditional));

        Assert.Contains(KdpCover.NoAuthorWarning, result.Warnings);
        Assert.DoesNotContain(result.Facts!, f => f.StartsWith("Front author line", StringComparison.Ordinal));
    }

    [Fact]
    public void An_arabic_script_title_keeps_its_story_font_but_is_still_gold_with_the_author_line()
    {
        var result = KdpCover.Build(Input("سلام دنیا") with { Language = "fa", Direction = PrintTheDamnBook.Core.Text.ReadingDirection.RightToLeft });

        using var pdf = PdfDocument.Open(result.Pdf);
        var letters = pdf.GetPage(1).Letters.Where(l => !string.IsNullOrWhiteSpace(l.Value)).ToList();
        Assert.DoesNotContain(letters, l => l.FontName?.Contains("CinzelDecorative", StringComparison.OrdinalIgnoreCase) == true);
        var title = letters.Where(l => l.FontName?.Contains("Vazirmatn", StringComparison.OrdinalIgnoreCase) == true && l.Value.Any(char.IsLetter) && l.FontSize >= 20).ToList(); // the back's credit lines are 14 pt or less
        Assert.NotEmpty(title);
        Assert.All(title, l => Assert.Equal(GoldRgb, Rgb(l.Color)));
        Assert.True(result.Fonts.AllEmbedded);
    }

    [Fact]
    public void A_drawn_title_leaves_the_author_line_once_and_no_title_text_and_says_so_in_the_report_facts()
    {
        var settings = KdpBookSettings.Empty.WithCoverText(KdpPictureKeys.Front, KdpCoverText.Drawn());

        var result = KdpCover.Build(Input(settings: settings));

        using var pdf = PdfDocument.Open(result.Pdf);
        var text = string.Join(' ', pdf.GetPage(1).GetWords().Select(w => w.Text));
        Assert.Equal(0, Count(text, "Freddy"));
        Assert.Equal(1, Count(text, "AUTHOR"));
        Assert.Contains("Front title: drawn in the picture (owner's choice)", result.Facts!);
        Assert.Contains(result.Facts!, f => f.StartsWith("Front author line: ANN AUTHOR", StringComparison.Ordinal));
    }

    [Fact]
    public void A_drawn_title_for_another_crop_still_draws_no_title_and_warns_to_look_at_the_window()
    {
        var settings = KdpBookSettings.Empty.WithCoverOffset(KdpPictureKeys.Front, 80).WithCoverText(KdpPictureKeys.Front, KdpCoverText.Drawn(40));

        var result = KdpCover.Build(Input(settings: settings));

        using var pdf = PdfDocument.Open(result.Pdf);
        var text = string.Join(' ', pdf.GetPage(1).GetWords().Select(w => w.Text));
        Assert.Equal(0, Count(text, "Freddy"));
        Assert.Contains(result.Warnings, w => w.Contains("drawn-title choice", StringComparison.Ordinal) && w.Contains("crop offset 40 px", StringComparison.Ordinal) && w.Contains("now uses 80 px", StringComparison.Ordinal));
    }

    [Fact]
    public void A_drawn_title_with_no_saved_author_box_warns_that_the_author_line_is_unchecked_against_the_banner()
    {
        var settings = KdpBookSettings.Empty.WithCoverText(KdpPictureKeys.Front, KdpCoverText.Drawn());

        var result = KdpCover.Build(Input(settings: settings));

        Assert.Contains(result.Warnings, w => w.Contains("unchecked against the drawn banner", StringComparison.Ordinal) && w.Contains("author box", StringComparison.Ordinal));
    }

    [Fact]
    public void A_drawn_author_leaves_the_title_once_and_no_author_text_and_says_so_in_the_report_facts()
    {
        var settings = KdpBookSettings.Empty.WithFrontAuthorDrawn(0);

        var result = KdpCover.Build(Input(settings: settings));

        using var pdf = PdfDocument.Open(result.Pdf);
        var text = string.Join(' ', pdf.GetPage(1).GetWords().Select(w => w.Text));
        Assert.Equal(1, Count(text, "Freddy"));
        Assert.Equal(0, Count(text, "AUTHOR"));
        Assert.Contains("Front author line: drawn in the picture (owner's choice)", result.Facts!);
        Assert.DoesNotContain(result.Facts!, f => f.StartsWith("Front author line: ANN", StringComparison.Ordinal));
        Assert.DoesNotContain(result.Warnings, w => w.Contains("bottom band", StringComparison.Ordinal));
    }

    [Fact]
    public void A_drawn_author_with_the_gold_title_warns_that_the_title_may_overlap_the_drawn_names()
    {
        var gold = KdpCover.Build(Input(settings: KdpBookSettings.Empty.WithFrontAuthorDrawn(0)));
        var drawnTitle = KdpCover.Build(Input(settings: KdpBookSettings.Empty.WithCoverText(KdpPictureKeys.Front, KdpCoverText.Drawn()).WithFrontAuthorDrawn(0)));
        var plain = KdpCover.Build(Input());

        Assert.Contains(KdpCover.DrawnAuthorTitleWarning, gold.Warnings);
        Assert.DoesNotContain(KdpCover.DrawnAuthorTitleWarning, drawnTitle.Warnings);
        Assert.DoesNotContain(KdpCover.DrawnAuthorTitleWarning, plain.Warnings);
    }

    [Fact]
    public void A_drawn_title_and_a_drawn_author_leave_the_front_with_no_text_and_no_bottom_band_warning()
    {
        var settings = KdpBookSettings.Empty.WithCoverText(KdpPictureKeys.Front, KdpCoverText.Drawn()).WithFrontAuthorDrawn(0);
        var input = new KdpCoverInput("Freddy and the Test", "en", Credits, SyntheticBook.Picture(1), null, 24, Settings: settings);

        var result = KdpCover.Build(input);

        using var pdf = PdfDocument.Open(result.Pdf);
        var page = pdf.GetPage(1);
        Assert.DoesNotContain(page.GetWords(), w => w.BoundingBox.Left > page.Width / 2); // the front panel; the plain back panel carries the title
        Assert.Contains("Front title: drawn in the picture (owner's choice)", result.Facts!);
        Assert.Contains("Front author line: drawn in the picture (owner's choice)", result.Facts!);
        Assert.DoesNotContain(result.Warnings, w => w.Contains("unchecked against the drawn banner", StringComparison.Ordinal));
    }

    [Fact]
    public void A_drawn_author_for_another_crop_still_draws_no_author_line_and_warns_to_look_at_the_window()
    {
        var settings = KdpBookSettings.Empty.WithCoverOffset(KdpPictureKeys.Front, 80).WithFrontAuthorDrawn(40);

        var result = KdpCover.Build(Input(settings: settings));

        using var pdf = PdfDocument.Open(result.Pdf);
        var text = string.Join(' ', pdf.GetPage(1).GetWords().Select(w => w.Text));
        Assert.Equal(0, Count(text, "AUTHOR"));
        Assert.Contains(result.Warnings, w => w.Contains("drawn-author choice", StringComparison.Ordinal) && w.Contains("crop offset 40 px", StringComparison.Ordinal) && w.Contains("now uses 80 px", StringComparison.Ordinal));
    }

    private static readonly (int R, int G, int B) GoldRgb = (0xF2, 0xC9, 0x4C);

    private static (int R, int G, int B) Rgb(IColor color)
    {
        var (r, g, b) = color.ToRGBValues();
        return ((int)Math.Round(r * 255), (int)Math.Round(g * 255), (int)Math.Round(b * 255));
    }

    private static int Count(string text, string word) => text.Split(word).Length - 1;
}
