using CloudLink.Core;
using Microsoft.UI.Dispatching;

namespace CloudLink;

/// <summary>
/// The safety net WPF's DispatcherUnhandledException gave: a fault is logged, shown in a message box, and the
/// program carries on. WinUI ends the process at once when an exception leaves an async void method or a
/// DispatcherQueue callback, without raising Application.UnhandledException, so every such method body runs
/// inside <see cref="Run(Action)"/> or catches into <see cref="Report"/> itself.
/// </summary>
static class Guard
{
    /// <summary>The window message boxes belong to; zero until the main window exists.</summary>
    public static IntPtr Owner { get; set; }

    /// <summary>Set once the main window has closed: work still finishing then is logged, never shown.</summary>
    public static bool Quiet { get; set; }

    /// <summary>Logs the fault and tells the user, in the words WPF used: the exception's message.</summary>
    public static void Report(Exception ex)
    {
        Log.Write("Unhandled: " + ex);
        if (Quiet) return;
        try { Native.ShowError(Owner, ex.Message); }
        catch (Exception inner) { Log.Write("Could not show the fault: " + inner.Message); }
    }

    /// <summary>Runs synchronous work, reporting whatever it throws.</summary>
    public static void Run(Action work)
    {
        try { work(); }
        catch (Exception ex) { Report(ex); }
    }

    /// <summary>For an async void method: <c>async void X_Click(...) => await Guard.RunAsync(async () => { ... });</c></summary>
    public static async Task RunAsync(Func<Task> work)
    {
        try { await work(); }
        catch (Exception ex) { Report(ex); }
    }

    /// <summary>Queues work on the window's thread, guarded. False if the queue has shut down.</summary>
    public static bool Enqueue(DispatcherQueue queue, Action work) => queue.TryEnqueue(() => Run(work));
}
