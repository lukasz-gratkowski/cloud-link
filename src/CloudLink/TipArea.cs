using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace CloudLink;

/// <summary>
/// Holds one button and shows the button's tooltip while the button is turned off (Paste, Browse, Settings and the
/// account buttons during a download). WinUI opens no tooltip over a disabled control and lets the pointer pass
/// through it, so this panel, exactly the button's size and behind it, takes the tooltip over until the button is
/// turned on again. It is not a focus stop and screen readers do not see it: the button keeps its name, its own
/// tooltip and its help text.
/// </summary>
public sealed partial class TipArea : Grid
{
    Control? _button;

    public TipArea()
    {
        Background = new SolidColorBrush(Colors.Transparent);   // so the pointer finds it where the button is
        Loaded += (_, _) =>
        {
            if (_button is not null || Children.OfType<Control>().FirstOrDefault() is not { } button) return;
            _button = button;
            button.IsEnabledChanged += (_, _) => Update();
            button.RegisterPropertyChangedCallback(ToolTipService.ToolTipProperty, (_, _) => Update());
            Update();
        };
    }

    // The tooltips are texts; a text can be given to two elements at once, an element could not.
    void Update()
    {
        if (_button is null) return;
        ToolTipService.SetToolTip(this, _button.IsEnabled ? null : ToolTipService.GetToolTip(_button) as string);
    }
}
