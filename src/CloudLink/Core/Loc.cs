using System.Globalization;
using System.Resources;

namespace CloudLink.Core;

/// <summary>
/// The texts people see, in English or Polish. They live in Resources\*.resx (English) and
/// Resources\*.pl.resx (Polish); a key's first part names the file: Main_ (main window), Dlg_ (Help,
/// Settings and other small windows), Core_ (download engine, sign-in, errors), Prov_ (OneDrive, SharePoint,
/// Google Drive). The log stays in English, for whoever reads it to help.
/// </summary>
public static class L
{
    static readonly Dictionary<string, ResourceManager> Managers = new()
    {
        ["Main"] = new("CloudLink.Resources.Main", typeof(L).Assembly),
        ["Dlg"] = new("CloudLink.Resources.Dialogs", typeof(L).Assembly),
        ["Core"] = new("CloudLink.Resources.Core", typeof(L).Assembly),
        ["Prov"] = new("CloudLink.Resources.Providers", typeof(L).Assembly),
    };

    /// <summary>The languages CloudLink speaks: the value kept in settings, and the name shown for it.</summary>
    public static readonly IReadOnlyList<string> Languages = ["en", "pl"];

    static CultureInfo _culture = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "pl"
        ? CultureInfo.GetCultureInfo("pl-PL") : CultureInfo.GetCultureInfo("en-US");

    // A test may speak another language for itself alone, without changing what tests running beside it see.
    static readonly AsyncLocal<CultureInfo?> ForTest = new();

    /// <summary>
    /// The language the texts are in. Numbers in them are written the same way (1.69 GB in English,
    /// 1,69 GB in Polish), so a sentence never mixes the two.
    /// </summary>
    public static CultureInfo Culture => ForTest.Value ?? _culture;

    public static bool IsPolish => Culture.TwoLetterISOLanguageName == "pl";

    /// <summary>
    /// Settles the language: "en" or "pl" as chosen in Settings, or "" to follow the Windows display
    /// language (Polish for a Polish Windows, English for any other). Called once, before any window opens.
    /// </summary>
    public static void Apply(string? choice)
    {
        _culture = Pick(choice);
        CultureInfo.DefaultThreadCurrentUICulture = _culture;
        Thread.CurrentThread.CurrentUICulture = _culture;
    }

    /// <summary>The Windows display language, as it was when CloudLink started.</summary>
    static readonly CultureInfo WindowsLanguage = CultureInfo.CurrentUICulture;

    internal static CultureInfo Pick(string? choice) => (choice?.Trim().ToLowerInvariant()) switch
    {
        "pl" => CultureInfo.GetCultureInfo("pl-PL"),
        "en" => CultureInfo.GetCultureInfo("en-US"),
        _ => WindowsLanguage.TwoLetterISOLanguageName == "pl" ? CultureInfo.GetCultureInfo("pl-PL") : CultureInfo.GetCultureInfo("en-US"),
    };

    /// <summary>The text for <paramref name="key"/>. A missing key shows as itself, which the tests rule out.</summary>
    public static string T(string key)
    {
        int cut = key.IndexOf('_');
        if (cut > 0 && Managers.TryGetValue(key[..cut], out var manager) && manager.GetString(key, Culture) is { } text)
            return text;
        return key;
    }

    /// <summary>The text for <paramref name="key"/> with {0}, {1}... filled in.</summary>
    public static string F(string key, params object?[] args) => string.Format(Culture, T(key), args);

    /// <summary>
    /// A text that depends on a count, such as "{0} file|{0} files" in English or
    /// "{0} plik|{0} pliki|{0} plików" in Polish. {0} is the count; further values follow as {1}, {2}...
    /// </summary>
    public static string P(string key, long count, params object?[] more)
    {
        string[] forms = T(key).Split('|');
        string form = forms[Math.Min(PluralIndex(count), forms.Length - 1)];
        return string.Format(Culture, form, [count, .. more]);
    }

    /// <summary>Which form a count takes: English one/other; Polish one/few/many.</summary>
    internal static int PluralIndex(long n)
    {
        n = Math.Abs(n);
        if (!IsPolish) return n == 1 ? 0 : 1;
        if (n == 1) return 0;
        long ten = n % 10, hundred = n % 100;
        return ten is >= 2 and <= 4 && hundred is < 12 or > 14 ? 1 : 2;
    }

    /// <summary>For tests: every key of every file, with the English and the Polish text.</summary>
    internal static IEnumerable<(string File, string Key, string English, string? Polish)> All()
    {
        foreach (var (prefix, manager) in Managers)
        {
            var english = manager.GetResourceSet(CultureInfo.InvariantCulture, true, false)!;
            var polish = manager.GetResourceSet(CultureInfo.GetCultureInfo("pl"), true, false);
            foreach (System.Collections.DictionaryEntry e in english)
                yield return (prefix, (string)e.Key, (string)e.Value!, polish?.GetString((string)e.Key));
        }
    }

    /// <summary>For tests: the Polish keys that have no English text.</summary>
    internal static IEnumerable<string> PolishOnly()
    {
        foreach (var (_, manager) in Managers)
        {
            var english = manager.GetResourceSet(CultureInfo.InvariantCulture, true, false)!;
            var polish = manager.GetResourceSet(CultureInfo.GetCultureInfo("pl"), true, false);
            if (polish is null) continue;
            foreach (System.Collections.DictionaryEntry e in polish)
                if (english.GetString((string)e.Key) is null) yield return (string)e.Key;
        }
    }

    /// <summary>For tests: the language for all tests ("en"), without touching any thread's culture.</summary>
    internal static void UseForAllTests(string language) => _culture = Pick(language);

    /// <summary>For one test: speak <paramref name="language"/> in this test's own flow of work only.</summary>
    internal static void UseInThisTest(string language) => ForTest.Value = Pick(language);
}

/// <summary>The addresses CloudLink opens, in the language it speaks.</summary>
public static class Links
{
    const string Repo = "https://github.com/lukasz-gratkowski/cloud-link/blob/main/";

    /// <summary>
    /// The user guide, optionally at an anchor such as "google-drive". The Store version sends English
    /// readers to amgcloud.io; the Polish guide is on GitHub until the site has one.
    /// </summary>
    public static string Guide(string? anchor = null)
    {
        string page = L.IsPolish ? Repo + "docs/pl/USER-GUIDE.md"
            : AppPackage.IsPackaged ? "https://amgcloud.io/apps/cloudlink/guide/" : Repo + "docs/USER-GUIDE.md";
        return anchor is null ? page : page + "#" + anchor;
    }

    public static string Privacy => L.IsPolish ? Repo + "docs/pl/PRIVACY.md" : "https://amgcloud.io/apps/cloudlink/privacy/";
}
