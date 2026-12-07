using PrintTheDamnBook.Core.Kdp.Styling;
using PrintTheDamnBook.Core.Text;
using static PrintTheDamnBook.Core.Tests.Kdp.Styling.StyleTestSupport;

namespace PrintTheDamnBook.Core.Tests.Kdp.Styling;

/// <summary>Slice 46 item E: the speaker colour rules and the fallback palette (<c>docs/design/kdp-typography.md</c>).</summary>
public class SpeakerColourTests
{
    private static readonly Rgb PalePink = new(0xFB, 0xE8, 0xEF);
    private static readonly IReadOnlyList<Rgb> Tints = [PalePink, new(0xE8, 0xF3, 0xFB), new(0xFB, 0xF5, 0xE0)];

    private static SpeakerInfo Speaker(string name, int lines) => new(name, lines, [1]);

    [Fact]
    public void A_dark_green_passes_every_rule()
    {
        Assert.Null(SpeakerColourRules.Check("#2F6B34", Tints, []));
    }

    [Fact]
    public void The_first_fallback_blue_is_close_to_the_blue_triplet_colour_so_a_saved_choice_may_not_use_it_but_the_fallback_does()
    {
        Assert.Contains("too close", SpeakerColourRules.Check("#1F4FA0", Tints, []), StringComparison.Ordinal);
        Assert.Null(SpeakerColourRules.Check("#1F4FA0", Tints, [], againstTriplets: false));
    }

    [Fact]
    public void A_colour_too_light_for_white_is_refused_with_the_contrast()
    {
        var why = SpeakerColourRules.Check("#9CB4E0", [], []);

        Assert.Contains("too light", why, StringComparison.Ordinal);
        Assert.Contains("white", why, StringComparison.Ordinal);
    }

    [Fact]
    public void A_colour_that_reads_on_white_but_not_on_a_tint_is_refused_naming_the_tint()
    {
        var darkTint = new Rgb(0x6A, 0x78, 0x90);

        var why = SpeakerColourRules.Check("#5B6BA0", [darkTint], []);

        Assert.Contains("#6A7890", why, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("#8B1A1A")]
    [InlineData("#A31515")]
    [InlineData("#9A1B4B")]
    public void A_red_is_refused(string hex)
    {
        Assert.Contains("red", SpeakerColourRules.Check(hex, [], []), StringComparison.Ordinal);
    }

    [Fact]
    public void A_dark_grey_with_no_chroma_is_not_red()
    {
        Assert.Null(SpeakerColourRules.Check("#4A4A4A", [], []));
    }

    [Fact]
    public void A_colour_close_to_another_speaker_or_to_a_triplet_colour_is_refused()
    {
        Assert.Contains("too close", SpeakerColourRules.Check("#1F4FA2", [], ["#1F4FA0"]), StringComparison.Ordinal);
        Assert.Contains("too close", SpeakerColourRules.Check("#1F5AA8", [], []), StringComparison.Ordinal);
    }

    [Fact]
    public void A_text_that_is_not_a_colour_is_refused()
    {
        Assert.Contains("not a colour", SpeakerColourRules.Check("blue", [], []), StringComparison.Ordinal);
    }

    [Fact]
    public void The_fallback_palette_gives_the_first_five_speakers_the_five_colours_in_order()
    {
        var speakers = new[] { Speaker("Seagull", 9), Speaker("Kathryn", 8), Speaker("Izzy", 4), Speaker("Billy", 3), Speaker("Pancake Polly", 2) };

        var result = SpeakerPalette.Resolve(speakers, new Dictionary<string, string>(), Tints);

        Assert.Equal(SpeakerPalette.Owner.Take(5).ToList(), speakers.Select(s => result.Colors[s.Name]).ToList());
        Assert.Equal(5, result.FallbackNames.Count);
        Assert.Empty(result.Rejected);
    }

    [Fact]
    public void Every_fallback_colour_reads_on_white_and_is_not_red()
    {
        foreach (var hex in SpeakerPalette.Fallback)
        {
            Assert.Null(SpeakerColourRules.Check(hex, Tints, [], againstTriplets: false));
        }
    }

    [Fact]
    public void A_saved_colour_is_used_and_the_others_take_the_fallback()
    {
        var speakers = new[] { Speaker("Seagull", 9), Speaker("Kathryn", 8) };

        var result = SpeakerPalette.Resolve(speakers, new Dictionary<string, string> { ["Kathryn"] = "#2F6B34" }, Tints);

        Assert.Equal("#2F6B34", result.Colors["Kathryn"]);
        Assert.Equal(SpeakerPalette.Owner[0], result.Colors["Seagull"]);
        Assert.Equal(["Seagull"], result.FallbackNames);
    }

    [Fact]
    public void A_saved_colour_that_fails_a_rule_is_refused_with_the_reason_and_the_fallback_is_used()
    {
        var result = SpeakerPalette.Resolve([Speaker("Seagull", 9)], new Dictionary<string, string> { ["Seagull"] = "#9CB4E0" }, Tints);

        Assert.Contains("too light", result.Rejected["Seagull"], StringComparison.Ordinal);
        Assert.Equal(SpeakerPalette.Owner[0], result.Colors["Seagull"]);
        Assert.Contains("Seagull", result.FallbackNames);
    }

    [Fact]
    public void Two_saved_colours_that_are_too_alike_keep_the_first_and_refuse_the_second()
    {
        var speakers = new[] { Speaker("Seagull", 9), Speaker("Kathryn", 8) };

        var result = SpeakerPalette.Resolve(speakers, new Dictionary<string, string> { ["Seagull"] = "#2F6B34", ["Kathryn"] = "#2F6B36" }, Tints);

        Assert.Equal("#2F6B34", result.Colors["Seagull"]);
        Assert.Contains("too close", result.Rejected["Kathryn"], StringComparison.Ordinal);
        Assert.NotEqual(result.Colors["Seagull"], result.Colors["Kathryn"]);
    }

    [Fact]
    public void A_palette_that_runs_out_still_gives_every_speaker_a_different_colour_that_reads()
    {
        var speakers = Enumerable.Range(1, 12).Select(i => Speaker($"Animal {i}", 20 - i)).ToList();

        var result = SpeakerPalette.Resolve(speakers, new Dictionary<string, string>(), Tints);

        Assert.Equal(12, result.Colors.Values.Distinct().Count());
        Assert.All(result.Colors.Values, hex => Assert.True(StyleColors.Contrast(StyleColors.Parse(hex), PalePink) >= 4.5, hex));
    }

    [Fact]
    public void Owner_colours_are_exempt_from_the_red_and_distance_rules_but_not_from_contrast_or_being_unique_in_a_book()
    {
        Assert.Null(SpeakerColourRules.Check("#9A3412", Tints, ["#047857"]));
        Assert.Null(SpeakerColourRules.Check("#0E7490", Tints, ["#047857"]));
        Assert.Null(SpeakerColourRules.Check("#1D4ED8", Tints, []));
        Assert.Contains("already another speaker", SpeakerColourRules.Check("#047857", Tints, ["#047857"]), StringComparison.Ordinal);
        Assert.Contains("too light", SpeakerColourRules.Check("#9333EA", [new Rgb(0x70, 0x40, 0xC0)], []), StringComparison.Ordinal);
    }

    [Fact]
    public void Seven_speakers_each_get_a_different_owner_colour()
    {
        var speakers = Enumerable.Range(1, 7).Select(i => Speaker($"Animal {i}", 20 - i)).ToList();

        var result = SpeakerPalette.Resolve(speakers, new Dictionary<string, string>(), Tints);

        Assert.Equal(SpeakerPalette.Owner.OrderBy(c => c), result.Colors.Values.OrderBy(c => c));
    }

    [Fact]
    public void The_owner_palette_is_pairwise_apart_except_the_documented_emerald_and_cyan_pair()
    {
        var close = new List<string>();
        for (var i = 0; i < SpeakerPalette.Owner.Count; i++)
        {
            for (var j = i + 1; j < SpeakerPalette.Owner.Count; j++)
            {
                var distance = SpeakerColourRules.Distance(StyleColors.Parse(SpeakerPalette.Owner[i]), StyleColors.Parse(SpeakerPalette.Owner[j]));
                Assert.True(distance >= 0.09, $"{SpeakerPalette.Owner[i]} and {SpeakerPalette.Owner[j]} are only {distance:0.000} apart");
                if (distance < SpeakerColourRules.MinDistance)
                {
                    close.Add($"{SpeakerPalette.OwnerNames[i]}/{SpeakerPalette.OwnerNames[j]}");
                }
            }
        }

        Assert.Equal(["Emerald/Cyan"], close);
    }

    [Fact]
    public void An_owner_colour_keeps_its_distance_from_a_saved_non_owner_colour_in_the_same_book()
    {
        Assert.Contains("too close", SpeakerColourRules.Check("#047857", Tints, ["#2F6B34"]), StringComparison.Ordinal);

        var result = SpeakerPalette.Resolve([Speaker("Seagull", 9), Speaker("Kathryn", 8)], new Dictionary<string, string> { ["Seagull"] = "#2F6B34" }, Tints);

        Assert.Equal("#2F6B34", result.Colors["Seagull"]);
        Assert.NotEqual("#047857", result.Colors["Kathryn"]);
        Assert.True(SpeakerColourRules.Distance(StyleColors.Parse(result.Colors["Seagull"]), StyleColors.Parse(result.Colors["Kathryn"])) >= SpeakerColourRules.MinDistance);
    }

    [Fact]
    public void Which_of_an_owner_colour_and_a_close_legacy_colour_is_refused_does_not_depend_on_speaker_order()
    {
        var saved = new Dictionary<string, string> { ["Seagull"] = "#047857", ["Kathryn"] = "#2F6B34" };

        var seagullFirst = SpeakerPalette.Resolve([Speaker("Seagull", 9), Speaker("Kathryn", 8)], saved, Tints);
        var kathrynFirst = SpeakerPalette.Resolve([Speaker("Kathryn", 9), Speaker("Seagull", 8)], saved, Tints);

        Assert.Equal("#047857", seagullFirst.Colors["Seagull"]);
        Assert.Equal("#047857", kathrynFirst.Colors["Seagull"]);
        Assert.Equal(["Kathryn"], seagullFirst.Rejected.Keys);
        Assert.Equal(["Kathryn"], kathrynFirst.Rejected.Keys);
    }

    [Fact]
    public void When_nothing_reads_on_the_tints_no_two_speakers_share_the_ink_fallback()
    {
        IReadOnlyList<Rgb> hopeless = [new Rgb(0x77, 0x77, 0x77)];
        var speakers = Enumerable.Range(1, 3).Select(i => Speaker($"Animal {i}", 20 - i)).ToList();

        var result = SpeakerPalette.Resolve(speakers, new Dictionary<string, string>(), hopeless);

        Assert.Equal(3, result.Colors.Values.Distinct(StringComparer.OrdinalIgnoreCase).Count());
    }

    [Fact]
    public void The_fallback_is_the_owner_palette_of_seven_and_each_colour_passes_contrast_on_white()
    {
        Assert.Equal(SpeakerPalette.Owner, SpeakerPalette.Fallback);
        Assert.Equal(7, SpeakerPalette.Owner.Count);
        Assert.Equal(SpeakerPalette.Owner.Count, SpeakerPalette.OwnerNames.Count);
        foreach (var hex in SpeakerPalette.Owner)
        {
            Assert.Null(SpeakerColourRules.Check(hex, [], [], againstTriplets: false));
        }
    }

    [Fact]
    public void Owner_colours_are_recognised_in_any_case_and_others_are_not()
    {
        Assert.True(SpeakerColourRules.IsOwnerColour("#9a3412"));
        Assert.True(SpeakerColourRules.IsOwnerColour("#1D4ED8"));
        Assert.False(SpeakerColourRules.IsOwnerColour("#17306E"));
        Assert.False(SpeakerColourRules.IsOwnerColour("blue"));
    }

    [Fact]
    public void An_eighth_speaker_gets_a_generated_colour_that_is_not_near_black()
    {
        var speakers = Enumerable.Range(1, 8).Select(i => Speaker($"Animal {i}", 20 - i)).ToList();

        var result = SpeakerPalette.Resolve(speakers, new Dictionary<string, string>(), Tints);

        var eighth = StyleColors.Parse(result.Colors["Animal 8"]);
        Assert.DoesNotContain(result.Colors["Animal 8"], SpeakerPalette.Owner);
        Assert.True(SpeakerPalette.Chroma(eighth) >= SpeakerPalette.Owner.Min(c => SpeakerPalette.Chroma(StyleColors.Parse(c))));
    }

    [Fact]
    public void A_saved_colour_outside_the_owner_palette_that_passes_the_old_rules_is_still_used()
    {
        var result = SpeakerPalette.Resolve([Speaker("Seagull", 9)], new Dictionary<string, string> { ["Seagull"] = "#2F6B34" }, Tints);

        Assert.Equal("#2F6B34", result.Colors["Seagull"]);
        Assert.Empty(result.FallbackNames);
    }
}
