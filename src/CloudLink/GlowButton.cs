using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;
using Windows.Foundation;

namespace CloudLink;

/// <summary>
/// The button with the soft glow (the PrimaryButton style). The glow's layers reach past the button, and WinUI
/// would count them in the rectangle it gives screen readers and other UI Automation clients, so Narrator's focus
/// box and the screenshot tool's marks were taller and wider than the button. This one reports the button's own
/// box, as WPF did.
/// </summary>
public sealed partial class GlowButton : Button
{
    protected override AutomationPeer OnCreateAutomationPeer() => new FacePeer(this);

    sealed partial class FacePeer(GlowButton owner) : ButtonAutomationPeer(owner)
    {
        protected override Rect GetBoundingRectangleCore()
        {
            var button = (FrameworkElement)Owner;
            if (button.XamlRoot is not { } root || button.ActualWidth <= 0 || button.Visibility != Visibility.Visible)
                return base.GetBoundingRectangleCore();
            try
            {
                // In the pixels of the window's client area, where WinUI's own rectangles are too (it adds the
                // window's place on the screen itself).
                Rect box = button.TransformToVisual(null).TransformBounds(new Rect(0, 0, button.ActualWidth, button.ActualHeight));
                double scale = root.RasterizationScale;
                return new Rect(box.X * scale, box.Y * scale, box.Width * scale, box.Height * scale);
            }
            catch (ArgumentException) { return base.GetBoundingRectangleCore(); }   // not in the visual tree just now
        }
    }
}
