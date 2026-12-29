using System.Text.RegularExpressions;

namespace CloudLink.Core;

/// <summary>
/// The GitHub exe is one file that .NET unpacks on its first start to %TEMP%\.net\&lt;exe name&gt;\&lt;build id&gt;\
/// (about 150 MB), once for every build, and nothing ever removes those folders. So that each update does not
/// leave the last one behind, the first running copy removes the folders of other builds that no program uses.
/// Only under %TEMP%\.net: when DOTNET_BUNDLE_EXTRACT_BASE_DIR sends .NET elsewhere, that can be any folder of
/// the user's, so nothing is removed at all.
/// </summary>
public static partial class UnpackedCopies
{
    /// <summary>
    /// How .NET names a build's folder (12 letters, digits, - and _), and the same with ".old", the name a folder
    /// gets here just before it is deleted. A folder still being unpacked has another name (the process number).
    /// </summary>
    [GeneratedRegex(@"^[A-Za-z0-9_-]{12}(\.old)?$")]
    private static partial Regex BuildFolder();

    /// <summary>The exe's own name, or the name a browser gives a second download of it: "CloudLink (1)".</summary>
    [GeneratedRegex(@"^CloudLink( \(\d+\))?$", RegexOptions.IgnoreCase)]
    private static partial Regex ExeFolder();

    /// <summary>A folder written to this recently may belong to a copy that is starting at this moment.</summary>
    internal static readonly TimeSpan Quiet = TimeSpan.FromMinutes(10);

    /// <summary>
    /// Files that every CloudLink build unpacks to the top of its folder: the WinUI builds unpack everything,
    /// so CloudLink.dll is there; the WPF ones (1.x) unpacked WPF's native libraries only. A folder with
    /// neither was not made by unpacking CloudLink, whatever its name.
    /// </summary>
    static readonly string[] Unpacked = ["CloudLink.dll", "wpfgfx_cor3.dll"];

    /// <summary>
    /// Where .NET unpacks a single-file program unless DOTNET_BUNDLE_EXTRACT_BASE_DIR names another folder:
    /// %TEMP%\.net, which holds nothing else.
    /// </summary>
    internal static string DefaultBase => Path.Combine(Path.GetTempPath(), ".net");

    /// <summary>
    /// Removes the other builds' folders on a background thread, a few seconds after start-up, and returns at
    /// once. Does nothing when this copy was not unpacked to %TEMP%\.net (a folder build, the Store package,
    /// a copy unpacked where DOTNET_BUNDLE_EXTRACT_BASE_DIR points). Never throws.
    /// </summary>
    public static void RemoveOthersSoon()
    {
        string? current = Current(AppContext.BaseDirectory, Environment.ProcessPath, DefaultBase);
        if (current is null) return;
        var thread = new Thread(() =>
        {
            try
            {
                Thread.Sleep(TimeSpan.FromSeconds(3));   // after the window has been drawn
                var removed = RemoveOthers(current, DateTime.UtcNow);
                if (removed.Count > 0) Log.Write("Unpacked copies of other builds removed: " + string.Join(", ", removed));
            }
            catch (Exception ex) { Log.Write("Old unpacked copies were not removed: " + ex.Message); }
        })
        { IsBackground = true, Priority = ThreadPriority.BelowNormal, Name = "Old unpacked copies" };
        thread.Start();
    }

    /// <summary>
    /// The folder this copy runs from when it was unpacked to <paramref name="extractionBase"/>, which is
    /// &lt;extractionBase&gt;\&lt;exe name&gt;\&lt;build id&gt;. Null when it runs from the exe's own folder, or from
    /// anywhere else (then nothing is touched): a folder that DOTNET_BUNDLE_EXTRACT_BASE_DIR names can be one the
    /// user keeps other things in.
    /// </summary>
    internal static string? Current(string baseDirectory, string? processPath, string extractionBase)
    {
        if (string.IsNullOrEmpty(processPath) || string.IsNullOrEmpty(baseDirectory) || string.IsNullOrEmpty(extractionBase)) return null;
        string folder = Path.TrimEndingDirectorySeparator(Path.GetFullPath(baseDirectory));
        string? exeFolder = Path.GetDirectoryName(Path.GetFullPath(processPath));
        if (exeFolder is null || string.Equals(folder, Path.TrimEndingDirectorySeparator(exeFolder), StringComparison.OrdinalIgnoreCase))
            return null;
        string? parent = Path.GetDirectoryName(folder);
        string name = Path.GetFileName(folder);
        if (parent is null || name.EndsWith(".old", StringComparison.Ordinal) || !BuildFolder().IsMatch(name)) return null;
        if (!string.Equals(Path.GetFileName(parent), Path.GetFileNameWithoutExtension(processPath), StringComparison.OrdinalIgnoreCase))
            return null;
        if (!string.Equals(Path.GetDirectoryName(parent), Path.TrimEndingDirectorySeparator(Path.GetFullPath(extractionBase)),
                StringComparison.OrdinalIgnoreCase))
            return null;
        return folder;
    }

    /// <summary>
    /// Deletes the build folders beside <paramref name="current"/>, and those under "CloudLink" and "CloudLink (n)"
    /// next to its parent, except the current one, any written to in the last <see cref="Quiet"/>, any that holds
    /// none of the files a CloudLink build unpacks, and any a running program uses: Windows refuses to rename a
    /// folder while a file in it is open or loaded, so each is renamed first and only deleted when that worked.
    /// A ".old" folder is one this code renamed and could not finish deleting, so it goes as it is.
    /// Returns the folders deleted.
    /// </summary>
    internal static List<string> RemoveOthers(string current, DateTime nowUtc)
    {
        var removed = new List<string>();
        string parent = Path.GetDirectoryName(current)!;
        string? root = Path.GetDirectoryName(parent);
        var exeFolders = new List<string> { parent };
        if (root is not null)
        {
            try
            {
                exeFolders.AddRange(Directory.GetDirectories(root)
                    .Where(d => ExeFolder().IsMatch(Path.GetFileName(d)) && !string.Equals(d, parent, StringComparison.OrdinalIgnoreCase)));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }

        foreach (string exeFolder in exeFolders)
        {
            string[] builds;
            try { builds = Directory.GetDirectories(exeFolder); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { continue; }

            // Leftovers of an earlier attempt (".old") first, so that a build's folder can take that name again.
            foreach (string build in builds.OrderByDescending(b => b.EndsWith(".old", StringComparison.Ordinal)))
            {
                string name = Path.GetFileName(build);
                if (!BuildFolder().IsMatch(name) || string.Equals(build, current, StringComparison.OrdinalIgnoreCase)) continue;
                try
                {
                    if (Directory.GetLastWriteTimeUtc(build) > nowUtc - Quiet) continue;
                    string doomed = build;
                    if (!name.EndsWith(".old", StringComparison.Ordinal))
                    {
                        if (!Unpacked.Any(file => File.Exists(Path.Combine(build, file)))) continue;
                        doomed = build + ".old";
                        if (Directory.Exists(doomed)) continue;
                        Directory.Move(build, doomed);   // refused while a running program uses the folder
                    }
                    Directory.Delete(doomed, recursive: true);
                    removed.Add(build);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
            }
        }
        return removed;
    }
}
