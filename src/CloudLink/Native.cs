using System.Runtime.InteropServices;

namespace CloudLink;

/// <summary>The few Windows functions the windows need that WinUI does not offer.</summary>
static partial class Native
{
    // ---- message boxes --------------------------------------------------------

    const uint MB_OK = 0x0, MB_YESNO = 0x4, MB_ICONERROR = 0x10, MB_ICONQUESTION = 0x20, MB_ICONINFORMATION = 0x40;
    const int IDYES = 6;

    /// <summary>True while one of CloudLink's message boxes is open (it runs a message loop of its own).</summary>
    public static bool AskingNow { get; private set; }

    /// <summary>
    /// A Yes/No question, owned by <paramref name="owner"/>, with the buttons in the Windows display language,
    /// as WPF's MessageBox had them. Returns false without asking if another box is already open: the window's
    /// timer and a second close request can reach CloudLink while the first box waits.
    /// </summary>
    public static bool Ask(IntPtr owner, string question) => Show(owner, question, MB_YESNO | MB_ICONQUESTION) == IDYES;

    public static void Inform(IntPtr owner, string text) => Show(owner, text, MB_OK | MB_ICONINFORMATION);

    public static void ShowError(IntPtr owner, string text) => Show(owner, text, MB_OK | MB_ICONERROR);

    static int Show(IntPtr owner, string text, uint type)
    {
        if (AskingNow) return 0;
        AskingNow = true;
        try { return MessageBoxW(owner, text, "CloudLink", type); }
        finally { AskingNow = false; }
    }

    [LibraryImport("user32.dll", StringMarshalling = StringMarshalling.Utf16)]
    private static partial int MessageBoxW(IntPtr hWnd, string text, string caption, uint type);

    // ---- windows ---------------------------------------------------------------

    const int GWLP_HWNDPARENT = -8;

    /// <summary>Makes <paramref name="owner"/> the owner of <paramref name="window"/>: it stays above it and goes with it.</summary>
    public static void SetOwner(IntPtr window, IntPtr owner) => SetWindowLongPtrW(window, GWLP_HWNDPARENT, owner);

    [LibraryImport("user32.dll")]
    private static partial IntPtr SetWindowLongPtrW(IntPtr hWnd, int index, IntPtr value);

    /// <summary>The window's scale: 1 at 96 dots per inch, 1.5 at 144.</summary>
    public static double Scale(IntPtr window)
    {
        uint dpi = GetDpiForWindow(window);
        return dpi == 0 ? 1 : dpi / 96.0;
    }

    [LibraryImport("user32.dll")]
    private static partial uint GetDpiForWindow(IntPtr hWnd);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool SetForegroundWindow(IntPtr hWnd);

    /// <summary>Lets another process (the running copy of CloudLink) bring its window to the front.</summary>
    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool AllowSetForegroundWindow(int processId);

    const int SM_REMOTESESSION = 0x1000;

    /// <summary>True over Remote Desktop, where every frame of an animation has to travel over the network.</summary>
    public static bool IsRemoteSession => GetSystemMetrics(SM_REMOTESESSION) != 0;

    [LibraryImport("user32.dll")]
    private static partial int GetSystemMetrics(int index);

    // ---- process ---------------------------------------------------------------

    /// <summary>
    /// The language of WinUI's own texts (the text box menu, for one), which follow the process's preferred
    /// UI language in an unpackaged program; set before Application.Start.
    /// </summary>
    public static bool SetProcessLanguage(string language) =>
        SetProcessPreferredUILanguages(0x8 /* MUI_LANGUAGE_NAME */, language + "\0\0", out _);

    /// <summary>
    /// The same for the Store version. A packaged process gets its preferred UI language again while WinUI
    /// starts, from the package's language list (the Windows display languages the package has, else English),
    /// which undoes <see cref="SetProcessLanguage"/>. This override puts the language first in that list.
    /// Windows keeps it for the package from one start to the next, so it is set at every start, English as
    /// well as Polish. Set before Application.Start.
    /// </summary>
    public static void SetPackageLanguage(string language)
    {
        try { Windows.Globalization.ApplicationLanguages.PrimaryLanguageOverride = language; }
        catch (Exception ex) { CloudLink.Core.Log.Write("The package's language could not be set: " + ex.Message); }
    }

    [LibraryImport("kernel32.dll", StringMarshalling = StringMarshalling.Utf16, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetProcessPreferredUILanguages(uint flags, string languages, out uint count);

    /// <summary>
    /// Keeps the PC awake while a download runs. Windows ties the request to the thread that makes it, so
    /// both calls come from the window's thread.
    /// </summary>
    public static void PreventSleep(bool on)
    {
        const uint Continuous = 0x80000000, SystemRequired = 0x00000001;
        SetThreadExecutionState(on ? Continuous | SystemRequired : Continuous);
    }

    [LibraryImport("kernel32.dll")]
    private static partial uint SetThreadExecutionState(uint flags);
}
