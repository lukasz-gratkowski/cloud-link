using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;

namespace CloudLink;

/// <summary>
/// A round mark in one of the theme's status colours: ok, active, warn, error, idle or track. Its template
/// (App.xaml) picks the brush through a visual state, so the colour follows a theme change by itself, as WPF's
/// DynamicResource did. Used for the account dots, the status badge and the dot in each file row.
/// </summary>
public sealed partial class StatusDot : Control
{
    public static readonly DependencyProperty KindProperty = DependencyProperty.Register(
        nameof(Kind), typeof(string), typeof(StatusDot), new PropertyMetadata("idle", (d, _) => ((StatusDot)d).Show(true)));

    public StatusDot()
    {
        DefaultStyleKey = typeof(StatusDot);
        IsTabStop = false;
    }

    public string Kind
    {
        get => (string)GetValue(KindProperty);
        set => SetValue(KindProperty, value);
    }

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        Show(false);
    }

    void Show(bool animate) =>
        VisualStateManager.GoToState(this, Kind is "ok" or "active" or "warn" or "error" or "track" ? Kind : "idle", animate);

    /// <summary>Decoration only: the text beside it says the same thing to a screen reader.</summary>
    protected override AutomationPeer? OnCreateAutomationPeer() => null;
}
