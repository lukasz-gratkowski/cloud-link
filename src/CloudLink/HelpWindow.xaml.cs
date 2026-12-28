using System.Diagnostics;
using CloudLink.Core;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Documents;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;

namespace CloudLink;

public sealed partial class HelpWindow : Window
{
    // Icon glyph, title, text. Kept short on purpose: one idea per card. Read when the window opens, in the language CloudLink speaks.
    static (string Glyph, string Title, string Text)[] Sections() =>
    [
        ("\uE71B", L.T("Dlg_Help_ShareLinks_Title"), L.T("Dlg_Help_ShareLinks_Text")),
        ("\uE77B", L.T("Dlg_Help_SigningIn_Title"), L.T("Dlg_Help_SigningIn_Text")),
        ("\uE769", L.T("Dlg_Help_Stopping_Title"), L.T("Dlg_Help_Stopping_Text")),
        ("\uE73E", L.T("Dlg_Help_Checking_Title"), L.T("Dlg_Help_Checking_Text")),
        ("\uE7BA", L.T("Dlg_Help_Problems_Title"), L.T("Dlg_Help_Problems_Text")),
        ("\uE72E", L.T("Dlg_Help_Safety_Title"), L.F("Dlg_Help_Safety_Text", AppPaths.Shown)),
    ];

    readonly Hyperlink _openFolder;

    public HelpWindow()
    {
        InitializeComponent();
        Title = L.T("Dlg_Help_Title");
        WindowPlacement.SetIcon(this);
        VersionText.Text = "CloudLink " + AppInfo.Display;
        ToolTipService.SetToolTip(VersionText, VersionText.Text);
        AutomationProperties.SetHelpText(VersionText, VersionText.Text);   // WPF gave screen readers the tooltip by itself
        var resources = Application.Current.Resources;
        StackPanel? last = null;
        foreach (var (glyph, title, text) in Sections())
        {
            var icon = new TextBlock
            {
                Text = glyph,
                FontFamily = (FontFamily)resources["IconFont"],
                FontSize = 20,
                Width = 36,
                Margin = new Thickness(0, 2, 8, 0),
                VerticalAlignment = VerticalAlignment.Top,
            };
            var words = new StackPanel();
            words.Children.Add(new TextBlock { Text = title, FontSize = 15, FontWeight = FontWeights.SemiBold });
            words.Children.Add(new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, Opacity = 0.8, LineHeight = 20, Margin = new Thickness(0, 4, 0, 0) });
            last = words;
            var row = new Grid { ColumnDefinitions = { new() { Width = GridLength.Auto }, new() { Width = new GridLength(1, GridUnitType.Star) } } };
            Grid.SetColumn(words, 1);
            row.Children.Add(icon);
            row.Children.Add(words);
            Topics.Children.Add(new Border
            {
                Style = (Style)resources["Card"],
                Padding = new Thickness(16),
                Margin = new Thickness(0, 0, 0, 10),
                Child = row,
            });
        }

        // The last card names the data folder. In the Store version that is a long address, so it can be opened from here.
        _openFolder = new Hyperlink();
        _openFolder.Inlines.Add(new Run { Text = L.T("Dlg_Help_OpenThatFolder") });
        _openFolder.Click += (_, _) => Guard.Run(() =>
        {
            Directory.CreateDirectory(AppPaths.Root);
            string explorer = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe");
            Process.Start(new ProcessStartInfo(explorer) { ArgumentList = { AppPaths.Root } });
        });
        var link = new TextBlock { Margin = new Thickness(0, 6, 0, 0) };
        link.Inlines.Add(_openFolder);
        last!.Children.Add(link);

        Theme.Follow(this, ShowLinkColour);
        Root.ActualThemeChanged += (_, _) => ShowLinkColour();
    }

    /// <summary>The link in the brand's active colour, as WPF had it; set again when the theme changes.</summary>
    void ShowLinkColour() => _openFolder.Foreground = Theme.Brush("ActiveBrush", Root);

    /// <summary>Opens Help over <paramref name="owner"/>: modal, as WPF's ShowDialog, or beside it (demo pictures).</summary>
    public Task ShowAsync(Window owner, bool modal)
    {
        WindowPlacement.CenterOnOwner(this, owner, 620, 700);
        return WindowPlacement.ShowOwnedAsync(this, owner, modal, resizable: true, minWidth: 600, minHeight: 420);
    }

    void GotIt_Click(object sender, RoutedEventArgs e) => Close();

    // Esc and Enter close Help, as WPF's IsCancel and IsDefault on "Got it" did; Enter on another button presses that one.
    void Close_Invoked(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
    {
        args.Handled = true;
        Close();
    }

    void Enter_Invoked(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
    {
        if (FocusManager.GetFocusedElement(Root.XamlRoot) is ButtonBase or Hyperlink) return;
        args.Handled = true;
        Close();
    }

    void OpenLog_Click(object sender, RoutedEventArgs e)
    {
        if (!File.Exists(Log.FilePath)) Log.Write("Log opened from Help.");
        Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "notepad.exe")) { ArgumentList = { Log.FilePath } });
    }

    void OpenPrivacy_Click(object sender, RoutedEventArgs e) =>
        Process.Start(new ProcessStartInfo(Links.Privacy) { UseShellExecute = true });
}
