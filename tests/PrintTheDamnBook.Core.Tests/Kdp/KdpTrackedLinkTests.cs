using System.Text.RegularExpressions;
using PrintTheDamnBook.Core.Dino;
using PrintTheDamnBook.Core.Kdp;

namespace PrintTheDamnBook.Core.Tests.Kdp;

public sealed class KdpTrackedLinkTests
{
    private static readonly DateOnly December2026 = new(2026, 12, 1);
    private const string Id = "0123456789abcdef0123";

    [Fact]
    public void Happy_birthday_seagull_in_english_in_december_2026_is_the_owners_link()
    {
        Assert.Equal("https://go.elinsoft.co.uk/books/paperback-happybirthdayseagull-en-2612?q=1", KdpTrackedLink.For("Happy Birthday Seagull", Id, "en", December2026));
    }

    [Fact]
    public void The_slug_matches_the_workers_pattern_and_fits_in_64_characters()
    {
        var slug = KdpTrackedLink.Slug("Happy Birthday Seagull", Id, "en", December2026);

        Assert.Matches(new Regex(@"^([a-z0-9]+)-([a-z0-9]+)-([a-z0-9]+)-(\d{4})$"), slug);
        Assert.True(slug.Length <= KdpTrackedLink.MaxSlugLength);
    }

    [Fact]
    public void Accents_are_folded_and_other_characters_dropped()
    {
        Assert.Equal("paperback-lefilsdelabelle-fr-2612", KdpTrackedLink.Slug("Le fils de la Bellé!", Id, "fr", December2026));
    }

    [Theory]
    [InlineData("قصة الأسد")]
    [InlineData("داستان")]
    [InlineData("桃太郎")]
    [InlineData("Ab")]
    public void A_title_with_fewer_than_three_latin_letters_uses_the_id(string title)
    {
        Assert.Equal("paperback-0123456789abcdef0123-fa-2612", KdpTrackedLink.Slug(title, Id, "fa", December2026));
    }

    [Fact]
    public void A_60_character_title_gives_a_30_character_name()
    {
        var slug = KdpTrackedLink.Slug(new string('a', 60), Id, "en", December2026);

        Assert.Equal("paperback-" + new string('a', 30) + "-en-2612", slug);
    }

    [Fact]
    public void The_longest_possible_link_is_at_most_84_bytes_for_any_language_length()
    {
        foreach (var language in new[] { "en", "fil", new string('x', 100) })
        {
            var url = KdpTrackedLink.For(new string('a', 200), Id, language, December2026);

            Assert.True(url.Length <= KdpTrackedLink.MaxLinkLength, url);
        }

        Assert.Equal(84, KdpTrackedLink.For(new string('a', 200), Id, "en", December2026).Length);
    }

    [Fact]
    public void Straße_and_other_letters_without_a_decomposition_are_transliterated()
    {
        Assert.Equal("paperback-strasse-de-2612", KdpTrackedLink.Slug("Straße", Id, "de", December2026));
        Assert.Equal("paperback-olaeoessldth-de-2612", KdpTrackedLink.Slug("ØlÆŒßŁĐÞ", Id, "de", December2026));
    }

    [Fact]
    public void A_very_long_title_is_cut_so_the_whole_slug_fits_in_64_characters()
    {
        var slug = KdpTrackedLink.Slug(new string('a', 200), Id, "en", December2026);

        Assert.True(slug.Length <= KdpTrackedLink.MaxSlugLength);
        Assert.EndsWith("-en-2612", slug, StringComparison.Ordinal);
        Assert.Matches(new Regex(@"^([a-z0-9]+)-([a-z0-9]+)-([a-z0-9]+)-(\d{4})$"), slug);
    }

    [Fact]
    public void A_slug_style_book_id_falls_back_to_its_letters_and_digits_without_hyphens()
    {
        Assert.Equal("paperback-freddyandtheslipper-fa-2612", KdpTrackedLink.Slug("فردی", "freddy-and-the-slipper", "fa", December2026));
        Assert.Equal("paperback-0123456789abcdef-fa-2612", KdpTrackedLink.Slug("فردی", "0123456789ABCDEF", "fa", December2026));
    }

    [Fact]
    public void Two_slug_style_book_ids_with_a_shared_start_give_different_slugs()
    {
        var slipper = KdpTrackedLink.Slug("فردی", "freddy-and-the-slipper", "fa", December2026);
        var bear = KdpTrackedLink.Slug("فردی", "freddy-and-the-bear", "fa", December2026);

        Assert.NotEqual(slipper, bear);
    }

    [Fact]
    public void A_very_long_language_part_never_throws_and_the_slug_still_fits()
    {
        var slug = KdpTrackedLink.Slug(new string('a', 200), Id, new string('x', 100), December2026);

        Assert.True(slug.Length <= KdpTrackedLink.MaxSlugLength);
        Assert.Matches(new Regex(@"^([a-z0-9]+)-([a-z0-9]+)-([a-z0-9]+)-(\d{4})$"), slug);
    }

    [Theory]
    [InlineData("fa-IR", "fa")]
    [InlineData("EN", "en")]
    [InlineData("pt-BR", "pt")]
    public void The_language_is_the_lower_case_primary_part(string language, string expected)
    {
        Assert.Contains($"-{expected}-2612", KdpTrackedLink.Slug("Some Title", Id, language, December2026), StringComparison.Ordinal);
    }

    [Fact]
    public void The_month_is_year_then_month_with_two_digits()
    {
        Assert.EndsWith("-2601", KdpTrackedLink.Slug("Some Title", Id, "en", new DateOnly(2026, 1, 31)), StringComparison.Ordinal);
    }

    [Fact]
    public void The_build_month_replaces_the_credits_month_and_year_and_the_front_matter_reads_it()
    {
        var credits = new DinoCredits("Ann Author", false, "Ashkan Sirous", 2026, 11);

        var dated = KdpEdition.WithMonth(credits, December2026)!;
        var matter = KdpFrontMatterWording.For("T", dated, 2000);

        Assert.Equal("December 2026", matter.DateLine);
        Assert.Equal("© 2026 Elinsoft Ltd. All rights reserved.", matter.CopyrightLines[^1]);
        Assert.Equal("November 2026", KdpFrontMatterWording.For("T", credits, 2000).DateLine);
    }

    [Fact]
    public void The_copyright_year_is_the_build_year_when_the_month_is_in_a_later_year()
    {
        var credits = new DinoCredits("Ann Author", false, "Ashkan Sirous", 2026, 11);

        var matter = KdpFrontMatterWording.For("T", KdpEdition.WithMonth(credits, new DateOnly(2027, 1, 5)), 2000);

        Assert.Equal("January 2027", matter.DateLine);
        Assert.Equal("© 2027 Elinsoft Ltd. All rights reserved.", matter.CopyrightLines[^1]);
    }

    [Fact]
    public void A_book_without_credits_stays_without_credits()
    {
        Assert.Null(KdpEdition.WithMonth((DinoCredits?)null, December2026));
    }
}
