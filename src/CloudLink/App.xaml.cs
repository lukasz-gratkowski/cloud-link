using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using CloudLink.Core;

namespace CloudLink;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        DispatcherUnhandledException += (_, args) =>
        {
            Log.Write("Unhandled: " + args.Exception);
            MessageBox.Show(args.Exception.Message, "CloudLink", MessageBoxButton.OK, MessageBoxImage.Error);
            args.Handled = true;
        };
        base.OnStartup(e);

        // The language is settled before any window opens; "--lang pl" or "--lang en" overrides the
        // setting, for documentation pictures.
        int lang = Array.IndexOf(e.Args, "--lang");
        L.Apply(lang >= 0 && lang + 1 < e.Args.Length ? e.Args[lang + 1] : Settings.Load().Language);

        // Two copies writing the same .part files would only get in each other's way.
        _single = new Mutex(true, @"Local\CloudLink.SingleInstance", out bool first);
        var wake = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\CloudLink.Wake");
        bool demo = Demo;
        AppInfo.ShowCommit = !demo;   // documentation pictures should not carry a commit
        Theme.Still = demo;           // nor be caught half-way through an animation
        if (!first && !demo)
        {
            AllowSetForegroundWindow(-1);   // let the running copy come to the front
            wake.Set();
            Shutdown();
            return;
        }

        if (e.Args.Contains("--software"))
            System.Windows.Media.RenderOptions.ProcessRenderMode = System.Windows.Interop.RenderMode.SoftwareOnly;
        if (e.Args.Contains("--light")) (ThemeMode, Theme.Forced) = (ThemeMode.Light, false);
        if (e.Args.Contains("--dark")) (ThemeMode, Theme.Forced) = (ThemeMode.Dark, true);
        Theme.Apply();
        Theme.Watch();
        var window = new MainWindow();
        window.Show();
        if (demo) return;
        new Thread(() =>
        {
            while (wake.WaitOne())
                Dispatcher.BeginInvoke(() =>
                {
                    if (window.WindowState == WindowState.Minimized) window.WindowState = WindowState.Normal;
                    window.Activate();
                });
        }) { IsBackground = true, Name = "Wake" }.Start();
    }

    Mutex? _single;

    /// <summary>The sample window for documentation pictures ("--demo"); never in an installed package.</summary>
    public static bool Demo { get; } = !AppPackage.IsPackaged && Environment.GetCommandLineArgs().Contains("--demo");

    [DllImport("user32.dll")]
    static extern bool AllowSetForegroundWindow(int processId);
}
