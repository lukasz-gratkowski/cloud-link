using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;
using CloudLink.Core;

namespace CloudLink;

/// <summary>
/// Progress on the taskbar button. The Windows App SDK has no API for it, so this is the shell's
/// ITaskbarList3, which WPF's TaskbarItemInfo used underneath. Source-generated COM ([GeneratedComInterface])
/// rather than [ComImport], so that it would also survive trimming.
/// </summary>
sealed partial class Taskbar(IntPtr window)
{
    public enum State { None = 0, Indeterminate = 1, Normal = 2, Error = 4, Paused = 8 }

    static ITaskbarList3? _list;
    static bool _failed;

    State _state = State.None;

    /// <summary>The shell's taskbar, or null where there is none to talk to (logged once).</summary>
    static ITaskbarList3? List
    {
        get
        {
            if (_list is not null || _failed) return _list;
            try
            {
                Guid clsid = new("56fdf344-fd6d-11d0-958a-006097c9a090"), iid = typeof(ITaskbarList3).GUID;
                Marshal.ThrowExceptionForHR(CoCreateInstance(clsid, 0, 1 /* CLSCTX_INPROC_SERVER */, iid, out nint unknown));
                var list = (ITaskbarList3)new StrategyBasedComWrappers().GetOrCreateObjectForComInstance(unknown, CreateObjectFlags.None);
                Marshal.Release(unknown);
                list.HrInit();
                _list = list;
            }
            catch (Exception ex)
            {
                _failed = true;
                Log.Write("Taskbar progress unavailable: " + ex.Message);
            }
            return _list;
        }
    }

    public State ProgressState
    {
        get => _state;
        set
        {
            _state = value;
            try { List?.SetProgressState(window, (int)value); }
            catch (Exception ex) when (ex is COMException or InvalidCastException) { }
        }
    }

    /// <summary>From 0 to 1, shown while the state is Normal, Paused or Error (as WPF's TaskbarItemInfo did).</summary>
    public double ProgressValue
    {
        set
        {
            // The shell would switch None or Indeterminate to Normal on its own; WPF never let that happen.
            if (_state is not (State.Normal or State.Paused or State.Error)) return;
            try { List?.SetProgressValue(window, (ulong)Math.Round(Math.Clamp(value, 0, 1) * 1000), 1000); }
            catch (Exception ex) when (ex is COMException or InvalidCastException) { }
        }
    }

    [GeneratedComInterface, Guid("ea1afb91-9e28-4b86-90e9-9e9f8a5eefaf")]
    internal partial interface ITaskbarList3
    {
        // ITaskbarList
        void HrInit();
        void AddTab(nint hwnd);
        void DeleteTab(nint hwnd);
        void ActivateTab(nint hwnd);
        void SetActiveAlt(nint hwnd);
        // ITaskbarList2
        void MarkFullscreenWindow(nint hwnd, [MarshalAs(UnmanagedType.Bool)] bool fullscreen);
        // ITaskbarList3 (only the two members used; later slots are not declared)
        void SetProgressValue(nint hwnd, ulong completed, ulong total);
        void SetProgressState(nint hwnd, int state);
    }

    [LibraryImport("ole32.dll")]
    private static partial int CoCreateInstance(in Guid clsid, nint outer, uint context, in Guid iid, out nint instance);
}
