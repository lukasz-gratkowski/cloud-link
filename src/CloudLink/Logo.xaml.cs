using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;

namespace CloudLink;

/// <summary>CloudLink's mark, drawn from shapes (WPF had it as a DrawingImage, which WinUI has no counterpart for).</summary>
public sealed partial class Logo : UserControl
{
    public Logo() => InitializeComponent();

    /// <summary>A picture next to the name: nothing for a screen reader to say, as WPF's Image without a name.</summary>
    protected override AutomationPeer? OnCreateAutomationPeer() => null;
}
