using System.Numerics;
using Microsoft.UI.Composition;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Hosting;

namespace CloudLink;

/// <summary>
/// The main progress bar: WinUI's ProgressBar with CloudLink's template (App.xaml, style BrandProgress), so it
/// keeps the RangeValue pattern screen readers read. <see cref="IsShimmering"/> runs the travelling highlight
/// over the filled part (over the whole bar while it is indeterminate). The highlight moves on the composition
/// thread: nothing is redrawn by the window's thread while it runs.
/// </summary>
public sealed partial class BrandProgressBar : ProgressBar
{
    const float Radius = 5;   // the bar's rounded ends, as in the template

    FrameworkElement? _fillShine, _busyShine;
    CompositionPropertySet? _clock;
    ScalarKeyFrameAnimation? _sweep;
    bool _shimmering, _running;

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

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _running = false;
        _fillShine = Prepare("FillShimmerHost", "FillShine");
        // The highlight covers the filled part only: its host takes the indicator's width, which the ProgressBar sets.
        if (GetTemplateChild("DeterminateProgressBarIndicator") is FrameworkElement indicator && GetTemplateChild("FillShimmerHost") is FrameworkElement fillHost)
            indicator.SizeChanged += (_, e) => fillHost.Width = e.NewSize.Width;
        _busyShine = Prepare("BusyShimmerHost", "BusyShine");
        Update();
    }

    /// <summary>
    /// Clips the host to its own rounded shape and lets the shine inside it slide from one side to the other:
    /// x = (t * 2 - 1) * width, where t runs from 0 to 1 every 1.8 seconds, as WPF's brush offset ran from -1 to 1.
    /// </summary>
    FrameworkElement? Prepare(string hostName, string shineName)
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

        var shape = compositor.CreateRoundedRectangleGeometry();
        shape.CornerRadius = new Vector2(Radius, Radius);
        var follow = compositor.CreateExpressionAnimation("host.Size");
        follow.SetReferenceParameter("host", size);
        shape.StartAnimation("Size", follow);
        hostVisual.Clip = compositor.CreateGeometricClip(shape);

        ElementCompositionPreview.SetIsTranslationEnabled(shine, true);
        var move = compositor.CreateExpressionAnimation("Vector3((clock.t * 2 - 1) * host.Size.X, 0, 0)");
        move.SetReferenceParameter("clock", _clock);
        move.SetReferenceParameter("host", size);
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
