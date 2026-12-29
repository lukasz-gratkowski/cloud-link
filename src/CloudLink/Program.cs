using CloudLink.Core;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;

namespace CloudLink;

/// <summary>
/// The entry point (DISABLE_XAML_GENERATED_MAIN). The language is settled and a second copy steps aside before
/// any XAML exists, in this order: CloudLink's language, WinUI's language, the single copy, then the windows.
/// </summary>
static class Program
{
    /// <summary>The command line without the program's own path.</summary>
    public static string[] Args { get; private set; } = [];

    [STAThread]
    static int Main(string[] args)
    {
        Args = args;
        WinRT.ComWrappersSupport.InitializeComWrappers();

        // The language is settled before any window is built, because the texts are read as it is built;
        // "--lang pl" or "--lang en" overrides the setting, for documentation pictures.
        int lang = Array.IndexOf(args, "--lang");
        L.Apply(lang >= 0 && lang + 1 < args.Length ? args[lang + 1] : Settings.Load().Language);

        // WinUI's own texts (the text box menu, for one) follow the process's language, not .NET's.
        Native.SetProcessLanguage(L.IsPolish ? "pl-PL" : "en-US");
        if (AppPackage.IsPackaged) Native.SetPackageLanguage(L.IsPolish ? "pl-PL" : "en-US");

        // Two copies writing the same .part files would only get in each other's way. These are the objects
        // every CloudLink since 1.2 uses, so this copy also finds an older one, or the Store one, and wakes it.
        var single = new Mutex(true, @"Local\CloudLink.SingleInstance", out bool first);
        var wake = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\CloudLink.Wake");
        bool demo = App.Demo;
        AppInfo.ShowCommit = !demo;   // documentation pictures should not carry a commit
        Theme.Still = demo;           // nor be caught half-way through an animation
        if (!first && !demo)
        {
            Native.AllowSetForegroundWindow(-1);   // let the running copy come to the front
            wake.Set();
            return 0;
        }

        // The single-file exe runs from a folder .NET unpacked it to under %TEMP%\.net, one for each build. With
        // no other CloudLink running, the folders older builds left there can go (a background thread does it).
        if (first) UnpackedCopies.RemoveOthersSoon();

        Application.Start(_start =>
        {
            SynchronizationContext.SetSynchronizationContext(
                new DispatcherQueueSynchronizationContext(DispatcherQueue.GetForCurrentThread()));
            _ = new App(demo ? null : wake);
        });
        GC.KeepAlive(single);
        return 0;
    }
}
