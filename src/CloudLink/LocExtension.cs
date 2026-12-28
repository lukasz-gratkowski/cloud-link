using CloudLink.Core;
using Microsoft.UI.Xaml.Markup;

namespace CloudLink;

/// <summary>
/// A text in the language CloudLink speaks, for XAML: <c>Text="{l:Loc Key=Main_Download}"</c>. WinUI's XAML
/// compiler takes named values only, so the WPF form <c>{l:Loc Main_Download}</c> does not compile. The text is
/// read once, when the window is built, which is why a language change applies at the next start.
/// </summary>
[MarkupExtensionReturnType(ReturnType = typeof(string))]
public sealed partial class LocExtension : MarkupExtension
{
    public string Key { get; set; } = "";

    protected override object ProvideValue() => L.T(Key);
}
