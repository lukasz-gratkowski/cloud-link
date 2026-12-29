using System.Numerics;
using CloudLink.Core;
using Microsoft.UI.Composition;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Hosting;
using Microsoft.UI.Xaml.Media;

namespace CloudLink;

/// <summary>
/// The main progress bar: WinUI's ProgressBar with CloudLink's template (App.xaml, style BrandProgress), so it
/// keeps the RangeValue pattern screen readers read. <see cref="Show"/> lets the fill glide to a new value, as
/// WPF eased the bar's value; <see cref="IsShimmering"/> runs the travelling highlight over the filled part (over
/// the whole bar while it is indeterminate). Both move on the composition thread: nothing is redrawn by the
/// window's thread while they run.
/// </summary>
public sealed partial class BrandProgressBar : ProgressBar
{
    const float Radius = 5;   // the bar's rounded ends, as in the template

    // WPF: DoubleAnimation to the new value in 350 ms with QuadraticEase EaseOut. That curve, y = 1 - (1 - t)^2,
    // is exactly the cubic Bezier with control points (1/3, 2/3) and (2/3, 1).
    static readonly TimeSpan GlideTime = TimeSpan.FromMilliseconds(350);
    static readonly Vector2 EaseIn = new(1 / 3f, 2 / 3f), EaseOut = new(2 / 3f, 1);

    FrameworkElement? _fillShine, _busyShine, _indicator;
    CompositionPropertySet? _clock, _fill;
    ScalarKeyFrameAnimation? _sweep;
    SpriteVisual? _glider;
    readonly FillGlide _glide = new();
    bool _shimmering, _running, _gliding;

    public BrandProgressBar()
    {
        RegisterPropertyChangedCallback(IsIndeterminateProperty, (_, _) => Update());
    }

    /// <summary>
    /// While the bar is indeterminate, WinUI's own peer puts an English "Busy" in front of the name, with no space
    /// ("BusyOverall progress", "BusyPostęp ogólny"). Screen readers get the name alone, as WPF gave it.
    /// </summary>
    protected override AutomationPeer OnCreateAutomationPeer() => new NamePeer(this);

    sealed partial class NamePeer(BrandProgressBar owner) : ProgressBarAutomationPeer(owner)
    {
        protected override string GetNameCore() =>
            AutomationProperties.GetName(Owner) is { Length: > 0 } name ? name : base.GetNameCore();
    }

    /// <summary>Whether the highlight travels (WPF's Tag="active").</summary>
    public bool IsShimmering
    {
        get => _shimmering;
        set { _shimmering = value; Update(); }
    }

    /// <summary>
    /// Shows a new value. With <paramref name="glide"/> the fill glides from where it is to the new value in
    /// 350 ms, slowing down towards the end, as WPF eased it; otherwise it moves at once. Value, and so what
    /// screen readers read, is the new value at once either way.
    /// </summary>
    public void Show(double value, bool glide)
    {
        if (glide && _glider is not null && _fill is not null && _indicator is not null)
        {
            if (!_gliding)
            {
                // The glider takes over the fill at the width it has now.
                _fill.InsertScalar("Width", (float)_indicator.ActualWidth);
                SetGliding(true);
            }
            if (value != Value) _glide.NewValue(ActualWidth);
            else _glide.Clear();
        }
        else
        {
            _glide.Clear();
            if (_gliding) SetGliding(false);
            if (_fill is not null && _indicator is not null)
            {
                _fill.StopAnimation("Width");
                _fill.InsertScalar("Width", (float)_indicator.ActualWidth);
            }
        }
        Value = value;
    }

    /// <summary>
    /// The glider is a composition sprite with the fill's gradient and rounded ends; while it draws the fill, the
    /// template's own indicator only measures where the fill should end, and stays invisible.
    /// </summary>
    void SetGliding(bool on)
    {
        _gliding = on;
        if (_glider is not null) _glider.IsVisible = on;
        if (_indicator is not null) _indicator.Opacity = on ? 0 : 1;
    }

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _running = _gliding = false;
        _glide.Clear();
        _indicator = GetTemplateChild("DeterminateProgressBarIndicator") as FrameworkElement;
        _glider = null;
        _fill = null;
        if (_indicator is not null && GetTemplateChild("GlideHost") is FrameworkElement glideHost)
            _glider = CreateGlider(glideHost, _indicator);

        _fillShine = Prepare("FillShimmerHost", "FillShine", _fill);
        _busyShine = Prepare("BusyShimmerHost", "BusyShine", null);
        // The ProgressBar sets the indicator's width. The highlight covers the filled part only: its host takes
        // that width, and its clip and sweep follow the fill as drawn, so they glide with it.
        var fillHost = GetTemplateChild("FillShimmerHost") as FrameworkElement;
        if (_indicator is not null)
            _indicator.SizeChanged += (_, e) =>
            {
                if (fillHost is not null) fillHost.Width = e.NewSize.Width;
                Follow((float)e.NewSize.Width);
            };
        Update();
    }

    /// <summary>
    /// The fill as drawn follows the indicator: gliding after a new value, at once after anything else, such as
    /// the bar itself getting wider or narrower (<see cref="FillGlide"/>).
    /// </summary>
    void Follow(float width)
    {
        if (_fill is null) return;
        if (_glide.Take(ActualWidth) && _gliding && _glider is not null)
        {
            var compositor = _glider.Compositor;
            var glide = compositor.CreateScalarKeyFrameAnimation();
            glide.InsertExpressionKeyFrame(0, "this.StartingValue");
            glide.InsertKeyFrame(1, width, compositor.CreateCubicBezierEasingFunction(EaseIn, EaseOut));
            glide.Duration = GlideTime;
            _fill.StartAnimation("Width", glide);
        }
        else
        {
            _fill.StopAnimation("Width");
            _fill.InsertScalar("Width", width);
        }
    }

    SpriteVisual CreateGlider(FrameworkElement host, FrameworkElement indicator)
    {
        var compositor = ElementCompositionPreview.GetElementVisual(host).Compositor;
        _fill = compositor.CreatePropertySet();
        _fill.InsertScalar("Width", (float)indicator.ActualWidth);
        _fill.InsertScalar("Height", (float)host.ActualHeight);
        host.SizeChanged += (_, e) => _fill?.InsertScalar("Height", (float)e.NewSize.Height);

        // The same gradient as the indicator, across the fill's own width.
        var brush = compositor.CreateLinearGradientBrush();
        brush.MappingMode = CompositionMappingMode.Relative;
        brush.StartPoint = new Vector2(0, 0);
        brush.EndPoint = new Vector2(1, 0);
        if (Application.Current.Resources["BrandGradientH"] is LinearGradientBrush gradient)
            foreach (var stop in gradient.GradientStops)
                brush.ColorStops.Add(compositor.CreateColorGradientStop((float)stop.Offset, stop.Color));

        var size = compositor.CreateExpressionAnimation("Vector2(fill.Width, fill.Height)");
        size.SetReferenceParameter("fill", _fill);
        var sprite = compositor.CreateSpriteVisual();
        sprite.Brush = brush;
        sprite.StartAnimation("Size", size);
        var shape = compositor.CreateRoundedRectangleGeometry();
        shape.CornerRadius = new Vector2(Radius, Radius);
        shape.StartAnimation("Size", size);
        sprite.Clip = compositor.CreateGeometricClip(shape);
        sprite.IsVisible = false;
        ElementCompositionPreview.SetElementChildVisual(host, sprite);
        return sprite;
    }

    /// <summary>
    /// Clips the host to its own rounded shape and lets the shine inside it slide from one side to the other:
    /// x = (t * 2 - 1) * width, where t runs from 0 to 1 every 1.8 seconds, as WPF's brush offset ran from -1 to 1.
    /// With <paramref name="fill"/>, the width is the fill as drawn, so the shine stays on the fill as it glides.
    /// </summary>
    FrameworkElement? Prepare(string hostName, string shineName, CompositionPropertySet? fill)
    {
        if (GetTemplateChild(hostName) is not FrameworkElement host || GetTemplateChild(shineName) is not FrameworkElement shine)
            return null;
        var hostVisual = ElementCompositionPreview.GetElementVisual(host);
        var compositor = hostVisual.Compositor;
        _clock ??= CreateClock(compositor);

        // The host's size, kept by SizeChanged: the indicator grows a little every quarter second while
        // downloading, and a property set update is all that costs.
        var size = compositor.CreatePropertySet();
        size.InsertVector2("Size", new Vector2((float)host.ActualWidth, (float)host.ActualHeight));
        host.SizeChanged += (_, e) => size.InsertVector2("Size", new Vector2((float)e.NewSize.Width, (float)e.NewSize.Height));
        string width = fill is null ? "host.Size.X" : "fill.Width";

        var shape = compositor.CreateRoundedRectangleGeometry();
        shape.CornerRadius = new Vector2(Radius, Radius);
        var follow = compositor.CreateExpressionAnimation($"Vector2({width}, host.Size.Y)");
        follow.SetReferenceParameter("host", size);
        if (fill is not null) follow.SetReferenceParameter("fill", fill);
        shape.StartAnimation("Size", follow);
        hostVisual.Clip = compositor.CreateGeometricClip(shape);

        ElementCompositionPreview.SetIsTranslationEnabled(shine, true);
        var move = compositor.CreateExpressionAnimation($"Vector3((clock.t * 2 - 1) * {width}, 0, 0)");
        move.SetReferenceParameter("clock", _clock);
        move.SetReferenceParameter("host", size);
        if (fill is not null) move.SetReferenceParameter("fill", fill);
        ElementCompositionPreview.GetElementVisual(shine).StartAnimation("Translation", move);
        return shine;
    }

    CompositionPropertySet CreateClock(Compositor compositor)
    {
        var clock = compositor.CreatePropertySet();
        clock.InsertScalar("t", 0);
        _sweep = compositor.CreateScalarKeyFrameAnimation();
        _sweep.InsertKeyFrame(0, 0, compositor.CreateLinearEasingFunction());
        _sweep.InsertKeyFrame(1, 1, compositor.CreateLinearEasingFunction());
        _sweep.Duration = TimeSpan.FromSeconds(1.8);
        _sweep.IterationBehavior = AnimationIterationBehavior.Forever;
        return clock;
    }

    void Update()
    {
        bool run = _shimmering && _clock is not null;
        if (_fillShine is not null) _fillShine.Visibility = run && !IsIndeterminate ? Visibility.Visible : Visibility.Collapsed;
        if (_busyShine is not null) _busyShine.Visibility = run && IsIndeterminate ? Visibility.Visible : Visibility.Collapsed;
        if (run == _running || _clock is null || _sweep is null) return;
        _running = run;
        if (run) _clock.StartAnimation("t", _sweep);
        else
        {
            _clock.StopAnimation("t");
            _clock.InsertScalar("t", 0);
        }
    }
}
