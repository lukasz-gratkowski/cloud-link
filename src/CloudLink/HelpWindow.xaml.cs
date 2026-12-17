using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using CloudLink.Core;

namespace CloudLink;

public partial class HelpWindow : Window
{
    // Icon glyph, title, text. Kept short on purpose: one idea per card. Read when the window opens, in the language CloudLink speaks.
    static (string Glyph, string Title, string Text)[] Sections() =>
    [
        ("", L.T("Dlg_Help_ShareLinks_Title"), L.T("Dlg_Help_ShareLinks_Text")),
        ("", L.T("Dlg_Help_SigningIn_Title"), L.T("Dlg_Help_SigningIn_Text")),
        ("", L.T("Dlg_Help_Stopping_Title"), L.T("Dlg_Help_Stopping_Text")),
        ("", L.T("Dlg_Help_Checking_Title"), L.T("Dlg_Help_Checking_Text")),
        ("", L.T("Dlg_Help_Problems_Title"), L.T("Dlg_Help_Problems_Text")),
        ("", L.T("Dlg_Help_Safety_Title"), L.F("Dlg_Help_Safety_Text", AppPaths.Shown)),
    ];

    public HelpWindow()
    {
        InitializeComponent();
        VersionText.Text = "CloudLink " + AppInfo.Display;
        VersionText.ToolTip = VersionText.Text;
        StackPanel? last = null;
        foreach (var (glyph, title, text) in Sections())
        {
            var icon = new TextBlock
            {
                Text = glyph,
                FontFamily = (System.Windows.Media.FontFamily)FindResource("IconFont"),
                FontSize = 20,
                Width = 36,
                Margin = new Thickness(0, 2, 8, 0),
                VerticalAlignment = VerticalAlignment.Top,
            };
            var words = new StackPanel();
            words.Children.Add(new TextBlock { Text = title, FontSize = 15, FontWeight = FontWeights.SemiBold });
            words.Children.Add(new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, Opacity = 0.8, LineHeight = 20, Margin = new Thickness(0, 4, 0, 0) });
            last = words;
            var row = new DockPanel();
            DockPanel.SetDock(icon, Dock.Left);
            row.Children.Add(icon);
            row.Children.Add(words);
            Topics.Children.Add(new Border
            {
                Style = (Style)FindResource("Card"),
                Padding = new Thickness(16),
                Margin = new Thickness(0, 0, 0, 10),
                Child = row,
            });
        }

        // The last card names the data folder. In the Store version that is a long address, so it can be opened from here.
        var open = new Hyperlink(new Run(L.T("Dlg_Help_OpenThatFolder")));
        open.SetResourceReference(TextElement.ForegroundProperty, "ActiveBrush");
        open.Click += (_, _) =>
        {
            Directory.CreateDirectory(AppPaths.Root);
            string explorer = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe");
            Process.Start(new ProcessStartInfo(explorer) { ArgumentList = { AppPaths.Root } });
        };
        last!.Children.Add(new TextBlock(open) { Margin = new Thickness(0, 6, 0, 0) });
    }

    void OpenLog_Click(object sender, RoutedEventArgs e)
    {
        if (!File.Exists(Log.FilePath)) Log.Write("Log opened from Help.");
        Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "notepad.exe")) { ArgumentList = { Log.FilePath } });
    }

    void OpenPrivacy_Click(object sender, RoutedEventArgs e) =>
        Process.Start(new ProcessStartInfo(Links.Privacy) { UseShellExecute = true });
}
