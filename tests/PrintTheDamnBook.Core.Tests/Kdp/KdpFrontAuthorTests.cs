using PrintTheDamnBook.Core.Dino;
using PrintTheDamnBook.Core.Kdp;
using PrintTheDamnBook.Core.Layout;
using PrintTheDamnBook.Core.Text;

namespace PrintTheDamnBook.Core.Tests.Kdp;

/// <summary>Slice 48: the front cover's author line, its box maths and its place in <c>kdp.json</c>.</summary>
public class KdpFrontAuthorTests
{
    private static readonly RectD Trim = new(0.125, 0.125, 8.5, 8.5);

    [Fact]
    public void One_author_is_written_in_capitals()
    {
        Assert.Equal("ASHKAN SIROUS", KdpCoverWording.FrontAuthorLine(new DinoCredits("Ashkan Sirous", false, "Ashkan Sirous", 2026, 12), "en"));
    }

    [Fact]
    public void Two_authors_are_joined_with_an_ampersand()
    {
        Assert.Equal("ELHAM SHAFIEI GOL & ASHKAN SIROUS", KdpCoverWording.FrontAuthorLine(new DinoCredits("Elham Shafiei Gol; Ashkan Sirous", false, "Ashkan Sirous", 2026, 12), "en"));
    }

    [Fact]
    public void A_retold_book_names_the_reteller_not_the_original_author()
    {
        Assert.Equal("ASHKAN SIROUS", KdpCoverWording.FrontAuthorLine(new DinoCredits("Hans Christian Andersen", true, "Ashkan Sirous", 2026, 3), "en"));
    }

    [Fact]
    public void A_book_with_no_author_name_has_no_author_line()
    {
        Assert.Null(KdpCoverWording.FrontAuthorLine(null, "en"));
        Assert.Null(KdpCoverWording.FrontAuthorLine(new DinoCredits("traditional", false, "Ashkan Sirous", 2026, 12), "en"));
        Assert.Null(KdpCoverWording.FrontAuthorLine(new DinoCredits(" ; ", false, "Ashkan Sirous", 2026, 12), "en"));
    }

    [Fact]
    public void A_name_is_spelled_as_the_language_writes_it()
    {
        var names = new Dictionary<string, IReadOnlyDictionary<string, string>> { ["fr"] = new Dictionary<string, string> { ["Ann"] = "Anne" } };

        Assert.Equal("ANNE", KdpCoverWording.FrontAuthorLine(new DinoCredits("Ann", false, "X", 2026, 1, names), "fr"));
    }

    [Theory]
    [InlineData("Happy Birthday Seagull!", true)]
    [InlineData("Le père Noël — été", true)]
    [InlineData("漢字", false)]
    [InlineData("سلام", false)]
    [InlineData("Ĉu vi ŝatas", false)]
    [InlineData("non‑breaking", false)]
    [InlineData("no break", false)]
    public void Only_titles_cinzel_carries_use_it(string title, bool latin)
    {
        Assert.Equal(latin, KdpCoverWording.IsCinzelSafe(title));
        Assert.Equal(latin ? KdpCoverWording.TitleFont : StoryFont.For(title), KdpCoverWording.TitleFontFor(title));
    }

    [Fact]
    public void The_title_band_skips_the_bands_the_author_line_may_take()
    {
        var bands = KdpCalmBand.Candidates(Trim, 7.5, 1);
        var luma = new LumaImage(2, 8, [.. Enumerable.Repeat((byte)128, 16)]);
        var author = KdpTextBoxMaths.AuthorFallbackBox(Trim);

        var index = KdpCalmBand.ChooseClear(bands, luma, (Trim.X, Trim.Y), (Trim.Width, Trim.Height), [author]);

        Assert.False(KdpTextBoxMaths.Overlaps(bands[index], author));
    }

    [Fact]
    public void With_no_author_line_the_calmest_band_is_chosen_as_before()
    {
        var bands = KdpCalmBand.Candidates(Trim, 7.5, 1);
        var luma = new LumaImage(2, 8, [.. Enumerable.Repeat((byte)128, 16)]);

        Assert.Equal(KdpCalmBand.Choose(bands, luma, (Trim.X, Trim.Y), (Trim.Width, Trim.Height)), KdpCalmBand.ChooseClear(bands, luma, (Trim.X, Trim.Y), (Trim.Width, Trim.Height), []));
    }

    [Fact]
    public void A_calm_bottom_band_is_not_taken_when_the_author_line_sits_there()
    {
        var bands = KdpCalmBand.Candidates(Trim, 7.5, 1);
        var pixels = new byte[2 * 85];
        for (var y = 0; y < 85; y++)
        {
            pixels[y * 2] = y >= 65 ? (byte)100 : (byte)(y % 2 == 0 ? 0 : 255);
            pixels[y * 2 + 1] = pixels[y * 2];
        }

        var luma = new LumaImage(2, 85, pixels);
        var origin = (Trim.X, Trim.Y);
        var size = (Trim.Width, Trim.Height);
        Assert.Equal(3, KdpCalmBand.Choose(bands, luma, origin, size));

        var index = KdpCalmBand.ChooseClear(bands, luma, origin, size, [KdpTextBoxMaths.AuthorFallbackBox(Trim)]);

        Assert.NotEqual(3, index);
    }

    [Fact]
    public void A_cjk_title_falls_back_to_the_story_font()
    {
        Assert.Equal(StoryFont.Andika, KdpCoverWording.TitleFontFor("漢字の本"));
        Assert.Equal(StoryFont.Vazirmatn, KdpCoverWording.AuthorFontFor("احمد"));
    }

    [Fact]
    public void The_fallback_band_sits_inside_the_safe_margin_at_the_bottom_with_its_baseline_near_half_an_inch_up()
    {
        var box = KdpTextBoxMaths.AuthorFallbackBox(Trim);

        Assert.Equal(Trim.X + KdpTextBoxMaths.SafeMarginInches, box.X, 6);
        Assert.Equal(Trim.Width - 2 * KdpTextBoxMaths.SafeMarginInches, box.Width, 6);
        Assert.Equal(Trim.Y + Trim.Height - KdpTextBoxMaths.SafeMarginInches, box.Y + box.Height, 6);
        var middleAbove = Trim.Y + Trim.Height - (box.Y + box.Height / 2);
        Assert.InRange(middleAbove, 0.55, 0.75);
    }

    [Fact]
    public void The_fallback_author_band_moves_to_the_top_when_the_title_holds_the_bottom_and_keeps_the_bottom_when_both_are_taken()
    {
        var bottom = KdpTextBoxMaths.AuthorFallbackBox(Trim);
        var (clearBox, clear) = KdpTextBoxMaths.AuthorFallbackBoxClearOf(Trim, new RectD(1, 1, 3, 0.5));
        var (movedBox, movedClear) = KdpTextBoxMaths.AuthorFallbackBoxClearOf(Trim, new RectD(1, bottom.Y - 0.1, 3, 0.6));
        var (stuckBox, stuckClear) = KdpTextBoxMaths.AuthorFallbackBoxClearOf(Trim, new RectD(0, 0, 9, 9));

        Assert.True(clear);
        Assert.Equal(bottom, clearBox);
        Assert.True(movedClear);
        Assert.Equal(Trim.Y + KdpTextBoxMaths.SafeMarginInches, movedBox.Y, 6);
        Assert.Equal(bottom.Height, movedBox.Height, 6);
        Assert.False(stuckClear);
        Assert.Equal(bottom, stuckBox);
    }

    [Fact]
    public void A_chosen_box_is_cut_to_the_safe_margin()
    {
        var box = KdpTextBoxMaths.ResolveAuthor(new KdpTextBox(0, 0.8, 1, 0.2), Trim, null)!.Value;

        Assert.True(box.X >= Trim.X + KdpTextBoxMaths.SafeMarginInches - 1e-9);
        Assert.True(box.Y + box.Height <= Trim.Y + Trim.Height - KdpTextBoxMaths.SafeMarginInches + 1e-9);
    }

    [Fact]
    public void A_chosen_box_that_overlaps_the_title_box_is_refused()
    {
        var title = new RectD(1, 6, 6, 1);

        Assert.Null(KdpTextBoxMaths.ResolveAuthor(new KdpTextBox(0.1, 0.7, 0.8, 0.15), Trim, title));
        Assert.NotNull(KdpTextBoxMaths.ResolveAuthor(new KdpTextBox(0.1, 0.7, 0.8, 0.15), Trim, new RectD(1, 1, 6, 1)));
    }

    [Fact]
    public void An_invalid_or_tiny_box_is_refused()
    {
        Assert.Null(KdpTextBoxMaths.ResolveAuthor(new KdpTextBox(0.9, 0.9, 0.5, 0.5), Trim, null));
        Assert.Null(KdpTextBoxMaths.ResolveAuthor(new KdpTextBox(0.1, 0.1, 0.05, 0.02), Trim, null));
    }

    [Fact]
    public void The_front_author_box_round_trips_through_the_file_and_is_tied_to_its_offset()
    {
        var settings = KdpBookSettings.Empty.WithCoverOffset(KdpPictureKeys.Front, 40).WithFrontAuthor(new KdpTextBox(0.1, 0.8, 0.8, 0.1), 40);

        var read = KdpBookSettings.Parse(settings.ToJson());

        Assert.Equal(new KdpTextBox(0.1, 0.8, 0.8, 0.1), read.FrontAuthor!.Box);
        Assert.Equal(40, read.FrontAuthor.ForOffsetPx);
        Assert.False(read.FrontAuthorStale);
        Assert.NotNull(read.UsableFrontAuthor);
        Assert.Contains("\"author\"", settings.ToJson(), StringComparison.Ordinal);
    }

    [Fact]
    public void A_front_author_box_made_for_another_offset_is_stale_and_not_used()
    {
        var read = KdpBookSettings.Empty.WithCoverOffset(KdpPictureKeys.Front, 80).WithFrontAuthor(new KdpTextBox(0.1, 0.8, 0.8, 0.1), 40);

        Assert.True(read.FrontAuthorStale);
        Assert.Null(read.UsableFrontAuthor);
    }

    [Fact]
    public void A_file_without_the_author_entry_still_reads_and_the_entry_can_be_cleared()
    {
        var old = KdpBookSettings.Parse("""{"pages":{},"covers":{"front":{"text":{"box":{"left":0.1,"top":0.1,"width":0.5,"height":0.2},"color":"#FFFFFF","shadow":"#000000"}}}}""");
        Assert.Null(old.FrontAuthor);
        Assert.NotNull(old.CoverText(KdpPictureKeys.Front));

        var cleared = old.WithFrontAuthor(new KdpTextBox(0.1, 0.8, 0.8, 0.1), 0).WithoutFrontAuthor();

        Assert.Null(cleared.FrontAuthor);
        Assert.DoesNotContain("author", cleared.ToJson(), StringComparison.Ordinal);
    }

    [Fact]
    public void A_drawn_author_round_trips_through_the_file_and_is_tied_to_its_offset()
    {
        var settings = KdpBookSettings.Empty.WithCoverOffset(KdpPictureKeys.Front, 40).WithFrontAuthorDrawn(40);

        var json = settings.ToJson();
        var read = KdpBookSettings.Parse(json);

        Assert.Contains("\"drawn\": true", json, StringComparison.Ordinal);
        Assert.True(read.FrontAuthorDrawn);
        Assert.Equal(KdpAuthorText.DrawnInPicture(40), read.FrontAuthor);
        Assert.Null(read.UsableFrontAuthor!.Box);
        Assert.False(read.FrontAuthorStale);
    }

    [Fact]
    public void An_author_box_does_not_write_drawn_and_a_drawn_choice_is_replaced_by_a_box_or_cleared()
    {
        var boxed = KdpBookSettings.Empty.WithFrontAuthorDrawn(0).WithFrontAuthor(new KdpTextBox(0.1, 0.8, 0.8, 0.1), 0);
        Assert.False(boxed.FrontAuthorDrawn);
        Assert.DoesNotContain("drawn", boxed.ToJson(), StringComparison.Ordinal);

        var cleared = KdpBookSettings.Empty.WithFrontAuthorDrawn(0).WithoutFrontAuthor();
        Assert.False(cleared.FrontAuthorDrawn);
        Assert.Null(cleared.FrontAuthor);
    }

    [Fact]
    public void A_drawn_author_on_the_back_or_an_empty_author_entry_is_refused()
    {
        Assert.Throws<KdpSettingsException>(() => KdpBookSettings.Parse("""{"pages":{},"covers":{"back":{"author":{"drawn":true}}}}"""));
        Assert.Throws<KdpSettingsException>(() => KdpBookSettings.Parse("""{"pages":{},"covers":{"front":{"author":{"forOffsetPx":3}}}}"""));
    }

    [Fact]
    public void A_drawn_author_with_a_box_is_refused()
    {
        Assert.Throws<KdpSettingsException>(() => KdpBookSettings.Parse("""{"pages":{},"covers":{"front":{"author":{"drawn":true,"box":{"left":0.9,"top":0.1,"width":0.5,"height":0.2}}}}}"""));
    }

    [Fact]
    public void An_author_entry_on_the_back_or_with_a_bad_box_is_refused()
    {
        Assert.Throws<KdpSettingsException>(() => KdpBookSettings.Parse("""{"pages":{},"covers":{"back":{"author":{"box":{"left":0.1,"top":0.1,"width":0.5,"height":0.2}}}}}"""));
        Assert.Throws<KdpSettingsException>(() => KdpBookSettings.Parse("""{"pages":{},"covers":{"front":{"author":{"box":{"left":0.9,"top":0.1,"width":0.5,"height":0.2}}}}}"""));
        Assert.Throws<KdpSettingsException>(() => KdpBookSettings.Empty.WithFrontAuthor(new KdpTextBox(0.9, 0.1, 0.5, 0.5), 0));
    }
}
