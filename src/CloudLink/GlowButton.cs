using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;
using Windows.Foundation;

namespace CloudLink;

/// <summary>
/// The button with the soft glow (the PrimaryButton style) and the hand pointer. The glow's layers reach past the
/// button, and WinUI would count them in the rectangle it gives screen readers and other UI Automation clients, so
/// Narrator's focus box and the screenshot tool's marks were taller and wider than the button. This one reports
/// the button's own box, as WPF did. It can also keep its focus ring hidden for the focus a window gives it when
/// it opens (<see cref="QuietAtOpen"/>).
/// </summary>
public sealed partial class GlowButton : Button
{
    FrameworkElement? _ring;
    bool _focusedBefore, _quiet;

    public GlowButton()
    {
        // The hand pointer, as 1.5.1's PrimaryButton style gave Download, Save and Got it (Cursor="Hand"). WinUI
        // lets only the control itself set it.
        ProtectedCursor = InputSystemCursor.Create(InputSystemCursorShape.Hand);
        GettingFocus += (_, e) => _quiet = QuietAtOpen && !_focusedBefore && e.OldFocusedElement is null;
        GotFocus += (_, _) =>
        {
            _focusedBefore = true;
            ShowRing();
        };
        LostFocus += (_, _) =>
        {
            _quiet = false;
            ShowRing();
        };
    }

    /// <summary>
    /// For the first button of a window (Settings' Save). WinUI gives the first control the focus when a window
    /// opens; WPF gave it to the window itself, so 1.5.1 showed no ring there until Tab, a click or CloudLink
    /// moved the focus. With this set, that first focus shows no ring; any later focus does.
    /// </summary>
    public bool QuietAtOpen { get; set; }

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _ring = GetTemplateChild("Ring") as FrameworkElement;
        ShowRing();
    }

    // The template's focus states show the ring; this only hides it during that first focus.
    void ShowRing()
    {
        if (_ring is not null) _ring.Opacity = _quiet ? 0 : 1;
    }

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
