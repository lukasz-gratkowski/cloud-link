using CloudLink.Core;
using Microsoft.UI.Xaml;

namespace CloudLink;

/// <summary>Placeholder while the WinUI window is being ported; replaced in the next commits.</summary>
public sealed partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        Title = "CloudLink";
        Guard.Owner = WindowPlacement.Handle(this);
        WindowPlacement.SetIcon(this);
        WindowPlacement.CenterOnScreen(this, 980, 800, 760, 600);
        Theme.Follow(this);
        VersionText.Text = L.F("Main_Version", AppInfo.Brief);
        Root.Loaded += async (_, _) => await Guard.RunAsync(async () =>
        {
            if (Program.Args.Contains("--help")) await new HelpWindow().ShowAsync(this, modal: !App.Demo);
            if (Program.Args.Contains("--settings")) await new SettingsWindow(new Settings(), Program.Args.Contains("--google-private") ? L.T("Main_Settings_GoogleSignInReason") : null).ShowAsync(this, modal: !App.Demo);
        });
    }

    /// <summary>A second copy was started: come forward.</summary>
    public void Wake()
    {
        if (AppWindow.Presenter is Microsoft.UI.Windowing.OverlappedPresenter { State: Microsoft.UI.Windowing.OverlappedPresenterState.Minimized } p) p.Restore();
        Activate();
        Native.SetForegroundWindow(WindowPlacement.Handle(this));
    }
}
