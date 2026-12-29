using CloudLink.Core;

namespace CloudLink.Tests;

/// <summary>The overall bar's fill glides to a new value, and follows a change of the bar's own size at once.</summary>
public sealed class FillGlideTests
{
    [Fact]
    public void A_new_value_glides_once()
    {
        var glide = new FillGlide();

        glide.NewValue(900);

        Assert.True(glide.Take(900));
        Assert.False(glide.Take(900));   // a later change of size, with no new value
    }

    [Fact]
    public void A_resize_after_a_value_too_small_to_move_the_fill_does_not_glide()
    {
        // A long download: the value moved by less than a pixel of fill, so the fill did not change size.
        // Then the window is maximised: the bar is wider, and the fill follows at once.
        var glide = new FillGlide();
        glide.NewValue(900);

        Assert.False(glide.Take(1350));
        Assert.False(glide.Take(1350));
    }

    [Fact]
    public void A_value_with_its_resize_in_the_same_layout_does_not_glide()
    {
        var glide = new FillGlide();
        glide.NewValue(900);

        Assert.False(glide.Take(1000));
    }

    [Fact]
    public void Nothing_glides_without_a_new_value_or_after_one_shown_at_once()
    {
        var glide = new FillGlide();
        Assert.False(glide.Take(900));

        glide.NewValue(900);
        glide.Clear();   // the run's start, the demo, or the same value again
        Assert.False(glide.Take(900));
    }

    [Fact]
    public void Each_new_value_can_glide_again()
    {
        var glide = new FillGlide();
        glide.NewValue(900);
        Assert.False(glide.Take(1200));   // resized

        glide.NewValue(1200);
        Assert.True(glide.Take(1200));
    }
}
