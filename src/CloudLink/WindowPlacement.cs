using System.Runtime.InteropServices;
using CloudLink.Core;
using Microsoft.UI;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Windows.Foundation;
using Windows.Graphics;

namespace CloudLink;

/// <summary>
/// Sizes in device-independent pixels, as WPF had them, turned into the physical pixels AppWindow works in;
/// centring on the screen or on the owner; and Help and Settings as owned, optionally modal windows.
/// </summary>
static partial class WindowPlacement
{
    public static IntPtr Handle(Window window) => Win32Interop.GetWindowFromWindowId(window.AppWindow.Id);

    /// <summary>Gives the window CloudLink's icon, read from the program's folder (the extraction folder for the single exe).</summary>
    public static void SetIcon(Window window)
    {
        string icon = Path.Combine(AppContext.BaseDirectory, "Assets", "CloudLink.ico");
        if (File.Exists(icon)) window.AppWindow.SetIcon(icon);
    }

    /// <summary>
    /// WPF's WindowStartupLocation=CenterScreen: the given size (outer, in DIPs) on the screen under the mouse,
    /// its height kept 24 DIPs short of the work area as the WPF window did.
    /// </summary>
    public static void CenterOnScreen(Window window, double width, double height, double minWidth, double minHeight)
    {
        GetCursorPos(out var cursor);
        var display = DisplayArea.GetFromPoint(new PointInt32(cursor.X, cursor.Y), DisplayAreaFallback.Nearest);
        double scale = MonitorScale(MonitorFromPoint(cursor, 2 /* MONITOR_DEFAULTTONEAREST */));
        var work = display.WorkArea;
        height = Math.Min(height, work.Height / scale - 24);
        var size = new SizeInt32(Px(width, scale), Px(height, scale));
        window.AppWindow.MoveAndResize(new RectInt32(
            work.X + Math.Max(0, (work.Width - size.Width) / 2), work.Y + Math.Max(0, (work.Height - size.Height) / 2),
            size.Width, size.Height));
        KeepMinimum(window, minWidth, minHeight, scale);
    }

    /// <summary>WPF's CenterOwner: the given size (outer, in DIPs) centred on the owner, inside the owner's screen.</summary>
    public static void CenterOnOwner(Window window, Window owner, double width, double height)
    {
        double scale = Native.Scale(Handle(owner));
        var size = new SizeInt32(Px(width, scale), Px(height, scale));
        window.AppWindow.Resize(size);
        Center(window, owner);
    }

    /// <summary>Puts the window's middle on the owner's middle, kept inside the owner's work area.</summary>
    public static void Center(Window window, Window owner)
    {
        var o = owner.AppWindow;
        var size = window.AppWindow.Size;
        var work = DisplayArea.GetFromWindowId(o.Id, DisplayAreaFallback.Nearest).WorkArea;
        int x = o.Position.X + (o.Size.Width - size.Width) / 2, y = o.Position.Y + (o.Size.Height - size.Height) / 2;
        x = Math.Clamp(x, work.X, Math.Max(work.X, work.X + work.Width - size.Width));
        y = Math.Clamp(y, work.Y, Math.Max(work.Y, work.Y + work.Height - size.Height));
        window.AppWindow.Move(new PointInt32(x, y));
    }

    /// <summary>
    /// WPF's SizeToContent="Height" with a MaxHeight of the work area less 24: the window keeps its width (outer,
    /// in DIPs) and gets the height its content asks for. Content taller than that scrolls inside.
    /// </summary>
    public static void FitHeight(Window window, Window owner, double width)
    {
        double scale = Native.Scale(Handle(owner));
        var app = window.AppWindow;
        app.Resize(new SizeInt32(Px(width, scale), Px(400, scale)));
        int frameWidth = app.Size.Width - app.ClientSize.Width, frameHeight = app.Size.Height - app.ClientSize.Height;
        var work = DisplayArea.GetFromWindowId(owner.AppWindow.Id, DisplayAreaFallback.Nearest).WorkArea;
        if (window.Content is not FrameworkElement content) return;
        content.Measure(new Size((app.Size.Width - frameWidth) / scale, double.PositiveInfinity));
        double wanted = content.DesiredSize.Height;
        int height = Math.Min(Px(wanted, scale) + frameHeight, work.Height - Px(24, scale));
        if (wanted > 0) app.Resize(new SizeInt32(app.Size.Width, height));
        Center(window, owner);
    }

    /// <summary>
    /// WPF's MinWidth and MinHeight. The presenter takes physical pixels, so they are worked out again when the
    /// window moves to a screen with another scale.
    /// </summary>
    static void KeepMinimum(Window window, double minWidth, double minHeight, double scale)
    {
        if (window.AppWindow.Presenter is not OverlappedPresenter presenter) return;
        void Set(double s)
        {
            presenter.PreferredMinimumWidth = Px(minWidth, s);
            presenter.PreferredMinimumHeight = Px(minHeight, s);
        }
        Set(scale);
        if (window.Content is FrameworkElement root)
            root.Loaded += (_, _) => root.XamlRoot.Changed += (sender, _) => Guard.Run(() => Set(sender.RasterizationScale));
    }

    /// <summary>
    /// Shows <paramref name="dialog"/> as a window of its own, owned by <paramref name="owner"/> (it stays above it,
    /// has no taskbar button, and closes with it) and, when <paramref name="modal"/>, keeps the owner disabled
    /// until it closes, as WPF's ShowDialog did. The task completes when the dialog has closed.
    /// The order matters: the owner first, then the presenter, then IsModal, then Show (critique 1.10).
    /// <paramref name="minWidth"/> and <paramref name="minHeight"/> (outer, in DIPs) belong to the new presenter,
    /// so they are set here: a minimum given to the window's first presenter goes with it.
    /// </summary>
    public static Task ShowOwnedAsync(Window dialog, Window owner, bool modal, bool resizable, double minWidth = 0, double minHeight = 0)
    {
        IntPtr ownerHandle = Handle(owner);
        Native.SetOwner(Handle(dialog), ownerHandle);
        var presenter = OverlappedPresenter.CreateForDialog();
        // Help can be resized, maximised and minimised as in WPF; Settings has only its close button.
        presenter.IsResizable = presenter.IsMaximizable = presenter.IsMinimizable = resizable;
        dialog.AppWindow.SetPresenter(presenter);
        if (modal) ((OverlappedPresenter)dialog.AppWindow.Presenter).IsModal = true;
        if (minWidth > 0) KeepMinimum(dialog, minWidth, minHeight, Native.Scale(ownerHandle));
        dialog.AppWindow.IsShownInSwitchers = false;

        var closed = new TaskCompletionSource();
        // WPF closed owned windows with their owner (a modeless one, in demo mode, can still be open).
        TypedEventHandler<object, WindowEventArgs> ownerClosed = (_, _) =>
        {
            try { dialog.Close(); }
            catch (Exception ex) { Log.Write("Closing an owned window: " + ex.Message); }
        };
        owner.Closed += ownerClosed;
        dialog.Closed += (_, _) =>
        {
            // The owner lives on; it must not keep this closed window, and all it holds, until it closes too.
            owner.Closed -= ownerClosed;
            closed.TrySetResult();
            // The owner is enabled again once the dialog has gone; then it gets the focus back.
            if (modal) Guard.Enqueue(owner.DispatcherQueue, () => owner.Activate());
        };
        dialog.AppWindow.Show();
        dialog.Activate();
        return closed.Task;
    }

    static int Px(double dips, double scale) => (int)Math.Round(dips * scale);

    static double MonitorScale(IntPtr monitor) =>
        GetDpiForMonitor(monitor, 0 /* MDT_EFFECTIVE_DPI */, out uint dpi, out _) == 0 && dpi > 0 ? dpi / 96.0 : 1;

    [StructLayout(LayoutKind.Sequential)]
    struct POINT { public int X, Y; }

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetCursorPos(out POINT point);

    [LibraryImport("user32.dll")]
    private static partial IntPtr MonitorFromPoint(POINT point, uint flags);

    [LibraryImport("shcore.dll")]
    private static partial int GetDpiForMonitor(IntPtr monitor, int type, out uint dpiX, out uint dpiY);
}
