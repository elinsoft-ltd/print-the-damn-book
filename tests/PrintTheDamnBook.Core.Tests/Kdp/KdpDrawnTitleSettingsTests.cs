using PrintTheDamnBook.Core.Kdp;

namespace PrintTheDamnBook.Core.Tests.Kdp;

/// <summary>Slice 51: the front picture carries its own title (<c>covers.front.text.drawnTitle</c>).</summary>
public class KdpDrawnTitleSettingsTests
{
    [Fact]
    public void A_drawn_title_choice_round_trips_with_its_crop_offset()
    {
        var settings = KdpBookSettings.Empty.WithCoverOffset(KdpPictureKeys.Front, 75).WithCoverText(KdpPictureKeys.Front, KdpCoverText.Drawn(75));

        var json = settings.ToJson();
        var read = KdpBookSettings.Parse(json);

        Assert.Contains("\"drawnTitle\": true", json, StringComparison.Ordinal);
        Assert.DoesNotContain("\"box\"", json, StringComparison.Ordinal);
        Assert.True(read.FrontTitleDrawn);
        Assert.Equal(KdpCoverText.Drawn(75), read.CoverText(KdpPictureKeys.Front));
        Assert.NotNull(read.UsableCoverText(KdpPictureKeys.Front));
    }

    [Fact]
    public void A_drawn_title_has_no_colours_to_read()
    {
        var ex = Assert.Throws<InvalidOperationException>(() => KdpCoverText.Drawn().Colors);

        Assert.Contains("no colours", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void A_choice_without_the_flag_round_trips_without_it()
    {
        var text = new KdpCoverText(new KdpTextBox(0.1, 0.05, 0.7, 0.2), "#FFFFFF", "#102030");
        var json = KdpBookSettings.Empty.WithCoverText(KdpPictureKeys.Front, text).ToJson();

        Assert.DoesNotContain("drawnTitle", json, StringComparison.Ordinal);
        Assert.False(KdpBookSettings.Parse(json).FrontTitleDrawn);
        Assert.Equal(text, KdpBookSettings.Parse(json).CoverText(KdpPictureKeys.Front));
    }

    [Fact]
    public void An_old_file_with_a_box_still_reads()
    {
        var old = KdpBookSettings.Parse("""{"pages":{},"covers":{"back":{"text":{"box":{"left":0.1,"top":0.1,"width":0.5,"height":0.2},"color":"#ffffff","shadow":"#000000"}}}}""");

        Assert.Equal("#FFFFFF", old.CoverText(KdpPictureKeys.Back)!.Color);
        Assert.False(old.CoverText(KdpPictureKeys.Back)!.DrawnTitle);
    }

    [Fact]
    public void A_text_choice_with_neither_a_box_nor_the_flag_is_rejected()
    {
        Assert.Throws<KdpSettingsException>(() => KdpBookSettings.Parse("""{"pages":{},"covers":{"front":{"text":{"color":"#FFFFFF","shadow":"#000000"}}}}"""));
    }

    [Fact]
    public void A_drawn_title_on_the_back_is_refused_when_set_and_when_read()
    {
        var ex = Assert.Throws<KdpSettingsException>(() => KdpBookSettings.Empty.WithCoverText(KdpPictureKeys.Back, KdpCoverText.Drawn()));
        Assert.Contains("front", ex.Message, StringComparison.Ordinal);
        Assert.Throws<KdpSettingsException>(() => KdpBookSettings.Parse("""{"pages":{},"covers":{"back":{"text":{"drawnTitle":true}}}}"""));
    }

    [Fact]
    public void A_drawn_title_for_another_crop_is_stale_but_still_drawn()
    {
        var settings = KdpBookSettings.Empty.WithCoverOffset(KdpPictureKeys.Front, 80).WithCoverText(KdpPictureKeys.Front, KdpCoverText.Drawn(40));

        Assert.True(settings.CoverTextStale(KdpPictureKeys.Front));
        Assert.Null(settings.UsableCoverText(KdpPictureKeys.Front));
        Assert.True(settings.FrontTitleDrawn);
    }
}
