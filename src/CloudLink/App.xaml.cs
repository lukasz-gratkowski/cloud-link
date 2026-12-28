using CloudLink.Core;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;

namespace CloudLink;

public partial class App : Application
{
    readonly EventWaitHandle? _wake;

    /// <param name="wake">Signalled by a second copy of CloudLink; null in demo mode, which nothing wakes.</param>
    public App(EventWaitHandle? wake)
    {
        _wake = wake;
        // The theme flags are read here because the application's theme can only be set before the first window.
        string[] args = Program.Args;
        if (args.Contains("--light")) Theme.Forced = false;
        if (args.Contains("--dark")) Theme.Forced = true;   // both given: dark wins, as in WPF
        if (Theme.Forced is bool dark) RequestedTheme = dark ? ApplicationTheme.Dark : ApplicationTheme.Light;
        // "--software" asked WPF to draw without the graphics card. WinUI has no such switch; it is accepted and ignored.

        InitializeComponent();

        // WPF showed any unexpected fault in a message box and carried on. WinUI raises this event for faults
        // in its own event handlers only; Guard covers async methods and queued work.
        UnhandledException += (_, e) =>
        {
            e.Handled = true;
            Guard.Report(e.Exception);
        };
        AppDomain.CurrentDomain.UnhandledException += (_, e) => Log.Write("Unhandled (ending): " + e.ExceptionObject);
        TaskScheduler.UnobservedTaskException += (_, e) =>
        {
            Log.Write("Unobserved task fault: " + e.Exception);
            e.SetObserved();
        };
    }

    /// <summary>The sample window for documentation pictures ("--demo"); never in an installed package.</summary>
    public static bool Demo { get; } = !AppPackage.IsPackaged && Environment.GetCommandLineArgs().Contains("--demo");

    public static MainWindow? Window { get; private set; }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        Theme.Watch();
        var window = Window = new MainWindow();
        window.Activate();
        if (_wake is null) return;

        // A second copy started: bring this one forward instead.
        new Thread(() =>
        {
            while (_wake.WaitOne())
                Guard.Enqueue(window.DispatcherQueue, window.Wake);
        }) { IsBackground = true, Name = "Wake" }.Start();
    }
}
