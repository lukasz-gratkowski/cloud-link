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
/// the button's own box, as WPF did. It can also keep its focus ring hidden for the focus WinUI itself gives it
/// as a window opens (<see cref="QuietAtOpen"/>).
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
        GettingFocus += (_, e) => _quiet = QuietAtOpen && !_focusedBefore && e.OldFocusedElement is null && !ByUser(e.FocusState);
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
    /// For the first button of a window (Settings' Save). When a window opens with nothing focused, WinUI may
    /// give the first control the focus itself; WPF gave it to the window, so 1.5.1 showed no ring there until
    /// Tab, a click or CloudLink moved the focus. With this set, that focus from WinUI shows no ring. A focus the
    /// user moves here by Tab, Shift+Tab or a click shows the ring, the first one included: the first Tab of a
    /// window that opened with only itself focused also comes from nothing, but it comes from a key. Only the
    /// button's first focus, from nothing and asked for as Programmatic, is quiet: WinUI's own, but also UI
    /// Automation's SetFocus, as a screen reader may call it. A press on the button while it holds that quiet
    /// focus does not bring the ring back either (WinUI raises no GettingFocus when the focus stays where it is);
    /// once the focus has left the button, every later focus shows it.
    /// </summary>
    public bool QuietAtOpen { get; set; }

    /// <summary>
    /// Whether the user's keys or pointer moved the focus here: Tab, Shift+Tab or an access key (Keyboard), or a
    /// click (Pointer). GettingFocus is told the focus state the move asked for; only the control's own FocusState
    /// is turned from Programmatic into Keyboard or Pointer afterwards, by the last input. The focus WinUI gives
    /// the first control as a window opens asks for Programmatic (Keyboard after a game controller, which then
    /// shows the ring as Tab does).
    /// </summary>
    static bool ByUser(FocusState state) => state is FocusState.Keyboard or FocusState.Pointer;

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
