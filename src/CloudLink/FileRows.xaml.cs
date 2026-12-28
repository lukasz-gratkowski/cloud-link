using Microsoft.UI.Xaml;

namespace CloudLink;

/// <summary>The file list's row template (FileRows.xaml); a class of its own so that its compiled bindings work.</summary>
public sealed partial class FileRows : ResourceDictionary
{
    public FileRows() => InitializeComponent();
}
