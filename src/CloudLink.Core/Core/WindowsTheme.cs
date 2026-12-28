using Microsoft.Win32;

namespace CloudLink.Core;

/// <summary>
/// The app mode chosen in Windows (Settings, Personalisation, Colours), read from the registry, so that any
/// window code can follow it without asking its own UI framework.
/// </summary>
public static class WindowsTheme
{
    const string PersonalizeKey = @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";

    public static bool IsDark => Equals(Registry.GetValue(PersonalizeKey, "AppsUseLightTheme", 1), 0);
}
