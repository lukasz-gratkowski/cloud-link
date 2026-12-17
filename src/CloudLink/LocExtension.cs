using System.Windows.Markup;
using CloudLink.Core;

namespace CloudLink;

/// <summary>A text in the language CloudLink speaks, for XAML: <c>Text="{l:Loc Main_Download}"</c>.</summary>
[MarkupExtensionReturnType(typeof(string))]
public sealed class LocExtension(string key) : MarkupExtension
{
    public string Key { get; set; } = key;

    public override object ProvideValue(IServiceProvider serviceProvider) => L.T(Key);
}
