using CloudLink.Core;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Windows.UI.ViewManagement;

namespace CloudLink;

/// <summary>
/// Light or dark, as Windows has it (Settings, Personalisation, Colours) unless --light or --dark says
/// otherwise. The brand's colours for each live in App.xaml's theme dictionaries (Default is the dark one);
/// high contrast uses the HighContrast dictionary, which Windows' contrast colours fill in.
/// </summary>
public static class Theme
{
    static readonly UISettings Settings = new();
    static readonly AccessibilitySettings Accessibility = new();
    static readonly List<(WeakReference<Window> Window, Action? Changed)> Windows = [];

    public static bool IsDark => WindowsTheme.IsDark;

    /// <summary>False when the user has turned animations off in Windows, or over a remote session.</summary>
    public static bool Motion => !Still && Settings.AnimationsEnabled && !Native.IsRemoteSession;

    /// <summary>Set for documentation pictures (--demo): nothing fades in or moves, so a capture shows the final state.</summary>
    public static bool Still { get; set; }

    /// <summary>Set by the --light (false) and --dark (true) development flags; otherwise Windows decides.</summary>
    public static bool? Forced { get; set; }

    public static bool HighContrast => Accessibility.HighContrast;

    /// <summary>The theme the windows show now.</summary>
    public static ElementTheme Current => (Forced ?? IsDark) ? ElementTheme.Dark : ElementTheme.Light;

    /// <summary>
    /// Gives the window the current theme, caption included, and keeps it in step from now on.
    /// <paramref name="changed"/> runs on the window's thread after any change of Windows' colours.
    /// </summary>
    public static void Follow(Window window, Action? changed = null)
    {
        var entry = (new WeakReference<Window>(window), changed);
        lock (Windows) Windows.Add(entry);
        Apply(window);
        window.Closed += (_, _) =>
        {
            lock (Windows) Windows.Remove(entry);
        };
    }

    static void Apply(Window window)
    {
        var theme = Current;
        if (window.Content is FrameworkElement root) root.RequestedTheme = theme;
        window.AppWindow.TitleBar.PreferredTheme = theme == ElementTheme.Dark ? TitleBarTheme.Dark : TitleBarTheme.Light;
    }

    /// <summary>Starts listening for Windows' colour settings (app mode, contrast). Once, at start.</summary>
    public static void Watch()
    {
        // Raised on a background thread; each window is updated on its own. A forced theme stays, but high
        // contrast can still come and go, which code-set colours hear of through their callback.
        Settings.ColorValuesChanged += (_, _) =>
        {
            (WeakReference<Window> Window, Action? Changed)[] open;
            lock (Windows) open = [.. Windows];
            foreach (var (reference, changed) in open)
            {
                if (!reference.TryGetTarget(out var window)) continue;
                Guard.Enqueue(window.DispatcherQueue, () =>
                {
                    Apply(window);
                    changed?.Invoke();
                });
            }
        };
    }

    /// <summary>
    /// A theme brush for code that sets colours itself (the dots, the badge, the help link), as the theme
    /// of <paramref name="scope"/> has it now. Such code re-applies it when the theme changes.
    /// </summary>
    public static Brush Brush(string key, FrameworkElement scope)
    {
        string name = HighContrast ? "HighContrast" : scope.ActualTheme == ElementTheme.Light ? "Light" : "Default";
        var dictionary = (ResourceDictionary)Application.Current.Resources.ThemeDictionaries[name];
        return (Brush)dictionary[key];
    }
}
