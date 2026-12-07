using PrintTheDamnBook.Core.Kdp.Styling;

namespace PrintTheDamnBook.Core.Tests.Kdp.Styling;

/// <summary>Slice 50: a continued quote keeps its speaker, "thought" and "cheered" are speech verbs, group quotes stay unattributed. Text is Happy Birthday Seagull's.</summary>
public class ContinuedQuoteTests
{
    private static readonly string[] Cast = ["Seagull", "Kathryn", "Pancake Polly"];

    private static List<StoryQuote> Quotes(string paragraph)
    {
        return StoryQuotes.Find(StoryTokens.Split(paragraph), StoryVoices.For(Cast, "en")!).ToList();
    }

    [Fact]
    public void Page_7_the_quote_after_said_Kathryn_is_Kathryns()
    {
        var quotes = Quotes("\"Because you were born on this very day, three years ago! That was the luckiest day of our lives. We just love you so much!\" said Kathryn. \"And now your friends are coming over, and we're going to celebrate!\"");

        Assert.Equal(["Kathryn", "Kathryn"], quotes.Select(q => q.Speaker));
    }

    [Fact]
    public void Page_7_a_squeaked_quote_is_Seagulls()
    {
        Assert.Equal("Seagull", Assert.Single(Quotes("\"But why today?\" squeaked Seagull.")).Speaker);
    }

    [Fact]
    public void Page_10_thought_attributes_and_the_next_quote_continues()
    {
        var quotes = Quotes("But Seagull looked all around. \"Hmm, something is missing!\" thought Seagull. \"That's right! Where's Pancake Polly?\"");

        Assert.Equal(["Seagull", "Seagull"], quotes.Select(q => q.Speaker));
    }

    [Fact]
    public void Page_14_thought_attributes_and_the_next_quote_continues()
    {
        var quotes = Quotes("Seagull shut her eyes tight. \"What's the best thing in the whole wide world?\" thought Seagull. \"Of course! My best friends and the ones I love, with me all the time! And lots of cake, of course!\"");

        Assert.Equal(["Seagull", "Seagull"], quotes.Select(q => q.Speaker));
    }

    [Fact]
    public void Page_16_a_group_quote_has_no_speaker_and_the_next_paragraph_quote_is_Kathryns()
    {
        var group = Assert.Single(Quotes("\"Hooray!\" everyone cheered."));
        var kathryn = Assert.Single(Quotes("\"You did it, Seagull!\" said Kathryn."));

        Assert.Null(group.Speaker);
        Assert.Equal("Kathryn", kathryn.Speaker);
    }

    [Fact]
    public void Page_12_a_group_song_has_no_speaker()
    {
        var quote = Assert.Single(Quotes("\"Happy birthday to you! ... Happy birthday to you!\" everybody sang."));

        Assert.Null(quote.Speaker);
        Assert.True(quote.IsSong);
    }

    [Fact]
    public void A_quote_after_narration_naming_another_character_keeps_its_own_result()
    {
        var quotes = Quotes("\"Hello,\" said Kathryn. Seagull smiled. \"Hi there!\"");

        Assert.Equal("Kathryn", quotes[0].Speaker);
        Assert.Null(quotes[1].Speaker);
    }

    [Fact]
    public void A_continued_quote_does_not_cross_a_paragraph_because_paragraphs_are_found_separately()
    {
        var second = Assert.Single(Quotes("\"Yes!\""));

        Assert.Null(second.Speaker);
    }

    [Theory]
    [InlineData("\"Hello,\" said Kathryn, and Seagull nodded. \"Hi there!\"")]
    [InlineData("\"A,\" said Kathryn as Seagull giggled. \"B.\"")]
    public void Comma_joined_narration_between_the_quotes_breaks_the_continuation(string paragraph)
    {
        var quotes = Quotes(paragraph);

        Assert.Equal("Kathryn", quotes[0].Speaker);
        Assert.Null(quotes[1].Speaker);
    }

    [Theory]
    [InlineData("\"Hello,\" said Kathryn. \"Hi!\" Seagull beamed.")]
    [InlineData("\"Hello,\" said Kathryn. \"Hi!\" Seagull smiled.")]
    public void Trailing_narration_naming_another_character_is_not_inherited(string paragraph)
    {
        Assert.Null(Quotes(paragraph)[1].Speaker);
    }

    [Fact]
    public void An_adverb_in_the_attribution_still_continues()
    {
        Assert.Equal(["Kathryn", "Kathryn"], Quotes("\"Hello,\" said Kathryn softly. \"Hi!\"").Select(q => q.Speaker));
    }

    [Fact]
    public void A_continued_quote_after_a_sung_quote_is_a_song_too()
    {
        var quotes = Quotes("\"Twinkle, twinkle,\" sang Kathryn. \"Little star.\"");

        Assert.Equal("Kathryn", quotes[1].Speaker);
        Assert.True(quotes[1].IsSong);
    }

    [Fact]
    public void Cheered_followed_by_a_name_does_not_attribute_to_that_name()
    {
        Assert.Null(Assert.Single(Quotes("\"Hooray!\" everyone cheered Seagull on.")).Speaker);
    }

    [Fact]
    public void Cheered_and_thought_after_a_name_attribute()
    {
        Assert.Equal("Seagull", Assert.Single(Quotes("\"Hooray!\" Seagull cheered.")).Speaker);
    }

    [Fact]
    public void A_clause_with_thought_or_cheered_is_still_a_refrain_candidate()
    {
        var voices = StoryVoices.For(Cast, "en")!;
        var tokens = StoryTokens.Split("Seagull thought and thought and thought.");
        var clause = new StoryClause(0, tokens.Count - 1, tokens.Count(t => t.IsWord), "k");

        Assert.False(voices.IsAttribution(tokens, clause));
    }

    [Fact]
    public void Two_quotes_with_no_words_between_them_do_not_continue()
    {
        var quotes = Quotes("Kathryn said, \"Hi.\" \"Hello.\"");

        Assert.Equal(["Kathryn", null], quotes.Select(q => q.Speaker));
    }

    [Theory]
    [InlineData("\"Hooray!\" cheered Seagull.", "Seagull")]
    [InlineData("\"Hooray!\" cheers Kathryn.", "Kathryn")]
    [InlineData("\"Hooray!\" cheered Pancake Polly!", "Pancake Polly")]
    [InlineData("\"Hooray!\" cheered Seagull on.", null)]
    [InlineData("\"Hooray!\" everyone cheered Seagull.", null)]
    public void Cheered_followed_by_a_name_that_ends_the_clause_attributes(string paragraph, string? speaker)
    {
        Assert.Equal(speaker, Assert.Single(Quotes(paragraph)).Speaker);
    }

    [Theory]
    [InlineData("\"Cake!\" Kathryn thought Seagull would like it.", "Kathryn")]
    [InlineData("\"Cake!\" thought Seagull. \"Yes!\"", "Seagull")]
    [InlineData("\"Hooray!\" cheered Seagull happily.", "Seagull")]
    [InlineData("\"Hooray!\" cheered Seagull on happily.", null)]
    public void Thought_follows_the_cheered_rule_and_one_ly_adverb_may_follow_the_name(string paragraph, string? speaker)
    {
        Assert.Equal(speaker, Quotes(paragraph)[0].Speaker);
    }

    [Theory]
    [InlineData("\"Hmm,\" thought Seagull to herself.", "Seagull")]
    [InlineData("\"Hooray!\" cheered Seagull aloud.", "Seagull")]
    [InlineData("\"Hooray!\" cheered Seagull on.", null)]
    public void One_aloud_or_to_herself_may_follow_the_name(string paragraph, string? speaker)
    {
        Assert.Equal(speaker, Assert.Single(Quotes(paragraph)).Speaker);
    }

    [Theory]
    [InlineData("Kathryn said, \"Let's go!\" Everyone cheered.", "Kathryn")]
    [InlineData("Kathryn said, \"Yes,\" and thought about cake.", "Kathryn")]
    [InlineData("\"Hooray!\" everyone cheered.", null)]
    [InlineData("\"Hooray!\" everybody sang.", null)]
    public void A_new_verb_clause_that_names_nobody_does_not_stop_the_backward_look(string paragraph, string? speaker)
    {
        Assert.Equal(speaker, Quotes(paragraph)[0].Speaker);
    }

    [Fact]
    public void A_cast_name_word_is_not_an_adverb_between_the_quotes()
    {
        Assert.Null(Quotes("\"A,\" said Kathryn Polly. \"B.\"")[1].Speaker);
        Assert.Equal("Pancake Polly", Quotes("\"A,\" said Pancake Polly. \"B.\"")[1].Speaker);
    }

    [Theory]
    [InlineData("\"A,\" said Kathryn. Only. \"B.\"")]
    [InlineData("\"A,\" said Kathryn. The family. \"B.\"")]
    [InlineData("\"A,\" said Kathryn. She sighed. \"B.\"")]
    public void Words_between_the_quotes_beyond_the_attribution_clause_break_the_continuation(string paragraph)
    {
        Assert.Null(Quotes(paragraph)[1].Speaker);
    }

    [Fact]
    public void A_pronoun_attribution_leaves_the_next_quote_null()
    {
        Assert.Equal([null, null], Quotes("\"B,\" she said. \"C.\"").Select(q => q.Speaker));
    }

    [Fact]
    public void An_inherited_speaker_does_not_chain_to_a_third_quote()
    {
        var quotes = Quotes("\"Hi,\" said Kathryn. \"Hello.\" \"Bye.\"");

        Assert.Equal(["Kathryn", "Kathryn", null], quotes.Select(q => q.Speaker));
    }

    [Fact]
    public void A_quote_with_its_own_attribution_is_not_overridden()
    {
        var quotes = Quotes("\"Hello,\" said Kathryn. \"Hi!\" said Seagull.");

        Assert.Equal(["Kathryn", "Seagull"], quotes.Select(q => q.Speaker));
    }
}
