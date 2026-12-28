using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using CloudLink.Core;

namespace CloudLink.Tests;

static class TestLanguage
{
    // The other tests compare English messages, whatever language this PC's Windows is in.
    [ModuleInitializer]
    internal static void English() => L.UseForAllTests("en");
}

/// <summary>Every text exists in English and Polish, fits the way the code uses it, and is used.</summary>
public sealed class LocalisationTests
{
    static readonly string Root = FindRoot();

    static string FindRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
            if (File.Exists(Path.Combine(dir.FullName, "CloudLink.sln"))) return dir.FullName;
        throw new InvalidOperationException("CloudLink.sln not found above " + AppContext.BaseDirectory);
    }

    /// <summary>
    /// A text asked for in XAML: <c>{l:Loc Main_Download}</c> (WPF) or <c>{l:Loc Key=Main_Download}</c>, the
    /// only form the WinUI XAML compiler accepts.
    /// </summary>
    static readonly Regex XamlUse = new(@"\{l:Loc\s+(?:Key\s*=\s*)?([A-Za-z0-9_]+)\s*\}");

    /// <summary>Source files of every project under src, without build output.</summary>
    static IEnumerable<string> Sources(string pattern) =>
        Directory.EnumerateFiles(Path.Combine(Root, "src"), pattern, SearchOption.AllDirectories)
            .Where(f => !f.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar)
                     && !f.Contains(Path.DirectorySeparatorChar + "bin" + Path.DirectorySeparatorChar));

    /// <summary>Each key the source asks for, and how: T (as it is), F (with values), P (by a count) or X (XAML).</summary>
    static List<(string Key, char How, string File)> Uses()
    {
        var uses = new List<(string, char, string)>();
        foreach (string file in Sources("*.cs"))
            foreach (Match m in Regex.Matches(File.ReadAllText(file), @"\bL\.(T|F|P)\(\s*""([A-Za-z0-9_]+)"""))
                uses.Add((m.Groups[2].Value, m.Groups[1].Value[0], Path.GetFileName(file)));
        foreach (string file in Sources("*.xaml"))
            foreach (Match m in XamlUse.Matches(File.ReadAllText(file)))
                uses.Add((m.Groups[1].Value, 'X', Path.GetFileName(file)));
        return uses;
    }

    [Theory]
    [InlineData("""<TextBlock Text="{l:Loc Main_Download}"/>""")]
    [InlineData("""<TextBlock Text="{l:Loc Key=Main_Download}"/>""")]
    [InlineData("""<TextBlock Text="{l:Loc  Key = Main_Download }"/>""")]
    public void A_text_asked_for_in_XAML_is_found_in_either_form(string xaml)
    {
        Assert.Equal("Main_Download", Assert.Single(XamlUse.Matches(xaml)).Groups[1].Value);
    }

    [Fact]
    public void The_texts_are_in_the_core_library_under_their_usual_names()
    {
        var core = typeof(L).Assembly;
        Assert.Equal("CloudLink.Core", core.GetName().Name);
        string[] files = ["Core", "Dialogs", "Main", "Providers"];
        Assert.Equal(files.Select(f => $"CloudLink.Resources.{f}.resources"), core.GetManifestResourceNames().Order(StringComparer.Ordinal));
        var polish = core.GetSatelliteAssembly(System.Globalization.CultureInfo.GetCultureInfo("pl"));
        Assert.Equal(files.Select(f => $"CloudLink.Resources.{f}.pl.resources"), polish.GetManifestResourceNames().Order(StringComparer.Ordinal));
    }

    static readonly List<(string File, string Key, string English, string? Polish)> Texts = L.All().ToList();

    static IEnumerable<string> Placeholders(string text) =>
        Regex.Matches(text, @"(?<!\{)\{(\d+)(?:[,:][^}]*)?\}").Select(m => m.Groups[1].Value).Distinct().Order();

    [Fact]
    public void Every_text_is_in_both_languages()
    {
        Assert.NotEmpty(Texts);
        Assert.Empty(Texts.Where(t => string.IsNullOrWhiteSpace(t.Polish)).Select(t => t.Key));
        Assert.Empty(L.PolishOnly());
        Assert.Empty(Texts.GroupBy(t => t.Key).Where(g => g.Count() > 1).Select(g => g.Key));
    }

    [Fact]
    public void Each_key_is_in_the_file_its_prefix_names()
    {
        var prefix = new Dictionary<string, string> { ["Main"] = "Main_", ["Dlg"] = "Dlg_", ["Core"] = "Core_", ["Prov"] = "Prov_" };
        Assert.Empty(Texts.Where(t => !t.Key.StartsWith(prefix[t.File], StringComparison.Ordinal)).Select(t => t.Key));
    }

    [Fact]
    public void Both_languages_fill_in_the_same_values()
    {
        var wrong = Texts
            .Where(t => t.Polish is not null)
            .Where(t => !Placeholders(t.English).SequenceEqual(Placeholders(t.Polish!.Replace('|', ' ')))
                     && !Placeholders(t.English.Replace('|', ' ')).SequenceEqual(Placeholders(t.Polish!.Replace('|', ' '))))
            .Select(t => t.Key);
        Assert.Empty(wrong);
    }

    [Fact]
    public void Texts_that_depend_on_a_count_have_every_form()
    {
        var plural = Texts.Where(t => t.English.Contains('|')).ToList();
        Assert.Empty(plural.Where(t => t.English.Split('|').Length != 2).Select(t => t.Key + " (English needs 2 forms)"));
        Assert.Empty(plural.Where(t => t.Polish!.Split('|').Length != 3).Select(t => t.Key + " (Polish needs 3 forms)"));
        Assert.Empty(Texts.Where(t => !t.English.Contains('|') && t.Polish!.Contains('|')).Select(t => t.Key));
    }

    [Fact]
    public void Every_key_the_program_asks_for_exists_and_every_text_is_used()
    {
        var uses = Uses();
        var defined = Texts.ToDictionary(t => t.Key);
        Assert.Empty(uses.Where(u => !defined.ContainsKey(u.Key)).Select(u => $"{u.Key} ({u.File})").Distinct());
        Assert.Empty(defined.Keys.Except(uses.Select(u => u.Key)));
    }

    [Fact]
    public void Each_text_is_asked_for_the_way_it_is_written()
    {
        var defined = Texts.ToDictionary(t => t.Key);
        var wrong = new List<string>();
        foreach (var (key, how, file) in Uses().Where(u => defined.ContainsKey(u.Key)))
        {
            var t = defined[key];
            bool plural = t.English.Contains('|');
            bool values = Placeholders(t.English).Any() || Placeholders(t.Polish!).Any();
            if (plural && how != 'P') wrong.Add($"{key} ({file}): depends on a count, use L.P");
            if (!plural && how == 'P') wrong.Add($"{key} ({file}): has no forms for a count, use L.T or L.F");
            if (!plural && values && how is 'T' or 'X') wrong.Add($"{key} ({file}): has {{0}}-style values, use L.F");
        }
        Assert.Empty(wrong);
    }

    [Fact]
    public void Texts_with_values_can_be_filled_in()
    {
        object[] values = Enumerable.Range(0, 10).Select(i => (object)i).ToArray();
        foreach (var t in Texts)
            foreach (string text in new[] { t.English, t.Polish! }.SelectMany(x => x.Split('|')))
                if (Placeholders(text).Any())
                    _ = string.Format(text, values);   // throws on a stray brace
    }

    [Fact]
    public void Texts_follow_the_house_style()
    {
        // No em or en dashes in either language; Polish quotes are „…”, not straight ones.
        Assert.Empty(Texts.Where(t => t.English.Contains('—') || t.English.Contains('–')).Select(t => t.Key + " (English)"));
        Assert.Empty(Texts.Where(t => t.Polish!.Contains('—') || t.Polish!.Contains('–')).Select(t => t.Key + " (Polish)"));
        Assert.Empty(Texts.Where(t => t.Polish!.Contains('"')).Select(t => t.Key + " (Polish: use „…”)"));
        Assert.Empty(Texts.Where(t => t.English != t.English.Trim() || t.Polish != t.Polish!.Trim()).Select(t => t.Key + " (space at an end)"));
    }

    [Theory]
    [InlineData("en", 0, 1)]
    [InlineData("en", 1, 0)]
    [InlineData("en", 2, 1)]
    [InlineData("en", 5, 1)]
    [InlineData("pl", 0, 2)]
    [InlineData("pl", 1, 0)]
    [InlineData("pl", 2, 1)]
    [InlineData("pl", 4, 1)]
    [InlineData("pl", 5, 2)]
    [InlineData("pl", 11, 2)]
    [InlineData("pl", 12, 2)]
    [InlineData("pl", 14, 2)]
    [InlineData("pl", 21, 2)]
    [InlineData("pl", 22, 1)]
    [InlineData("pl", 104, 1)]
    [InlineData("pl", 112, 2)]
    [InlineData("pl", 1000, 2)]
    public void Counts_take_the_form_their_language_uses(string language, long n, int form)
    {
        L.UseInThisTest(language);
        Assert.Equal(form, L.PluralIndex(n));
    }

    [Theory]
    [InlineData("en", "https://amgcloud.io/apps/cloudlink/")]
    [InlineData("pl", "https://amgcloud.io/pl/apps/cloudlink/")]
    public void The_guide_and_privacy_statement_open_on_amgcloud_io_in_the_window_language(string language, string site)
    {
        L.UseInThisTest(language);
        Assert.Equal(site + "guide/#google-drive", Links.Guide("google-drive"));
        Assert.Equal(site + "guide/", Links.Guide());
        Assert.Equal(site + "privacy/", Links.Privacy);
    }

    [Fact]
    public void A_Polish_text_is_found_when_CloudLink_speaks_Polish()
    {
        L.UseInThisTest("pl");
        Assert.Equal("Zapisz", L.T("Dlg_Save"));
        L.UseInThisTest("en");
        Assert.Equal("Save", L.T("Dlg_Save"));
    }
}
