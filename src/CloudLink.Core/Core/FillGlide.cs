namespace CloudLink.Core;

/// <summary>
/// When the overall bar's fill glides. As 1.5.1 eased only the bar's value, the fill glides after a new value,
/// and only while the bar is as wide as it was when the value came. When the bar itself changes size (the window
/// resized or maximised, a move to another screen), the fill follows at once. A new value can be too small to
/// move the fill by a whole pixel, so no change of the fill's size may follow it; without the width check, the
/// next resize would then glide as if it were that value.
/// </summary>
public sealed class FillGlide
{
    double _barWidth = double.NaN;

    /// <summary>A new value is shown, with gliding, on a bar <paramref name="barWidth"/> wide.</summary>
    public void NewValue(double barWidth) => _barWidth = barWidth;

    /// <summary>A value is shown without gliding (or the same value again): the next change of size does not glide.</summary>
    public void Clear() => _barWidth = double.NaN;

    /// <summary>
    /// The fill changed size on a bar <paramref name="barWidth"/> wide: true if it glides there. One new value
    /// glides once at most; every later change of size follows at once until the next new value.
    /// </summary>
    public bool Take(double barWidth)
    {
        bool glide = _barWidth == barWidth;
        _barWidth = double.NaN;
        return glide;
    }
}
