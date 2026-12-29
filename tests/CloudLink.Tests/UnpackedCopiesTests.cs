using CloudLink.Core;

namespace CloudLink.Tests;

/// <summary>
/// The single-file exe's clean-up of the folders older builds left under %TEMP%\.net. Everything happens in a
/// folder of the test's own that stands for %TEMP%\.net; nothing outside it is touched.
/// </summary>
public sealed class UnpackedCopiesTests : IDisposable
{
    readonly string _net = Path.Combine(Path.GetTempPath(), "cloudlink-tests-" + Guid.NewGuid().ToString("N"), ".net");
    static readonly DateTime Now = DateTime.UtcNow;
    static readonly DateTime LastWeek = Now.AddDays(-7);

    public void Dispose()
    {
        try { Directory.Delete(Path.GetDirectoryName(_net)!, recursive: true); } catch (IOException) { }
    }

    /// <summary>A build folder with a file in it, last written at <paramref name="written"/>.</summary>
    string Build(string relative, DateTime written)
    {
        string folder = Path.Combine(_net, relative);
        Directory.CreateDirectory(Path.Combine(folder, "pl"));
        File.WriteAllText(Path.Combine(folder, "CloudLink.dll"), "x");
        File.WriteAllText(Path.Combine(folder, "pl", "CloudLink.Core.resources.dll"), "x");
        Directory.SetLastWriteTimeUtc(folder, written);
        return folder;
    }

    /// <summary>A folder holding <paramref name="files"/>, last written at <paramref name="written"/>.</summary>
    string Folder(string relative, DateTime written, params string[] files)
    {
        string folder = Path.Combine(_net, relative);
        Directory.CreateDirectory(folder);
        foreach (string file in files) File.WriteAllText(Path.Combine(folder, file), "x");
        Directory.SetLastWriteTimeUtc(folder, written);
        return folder;
    }

    [Fact]
    public void Only_an_unpacked_copy_has_a_current_folder()
    {
        string unpacked = Path.Combine(_net, "CloudLink", "g2SKVx4Kq9K8");
        Assert.Equal(unpacked, UnpackedCopies.Current(unpacked + @"\", @"D:\Downloads\CloudLink.exe", _net));
        Assert.Equal(unpacked, UnpackedCopies.Current(unpacked, @"D:\Downloads\cloudlink.EXE", _net + @"\"));
        string renamed = Path.Combine(_net, "CloudLink (1)", "qL-8nkPDysGF");
        Assert.Equal(renamed, UnpackedCopies.Current(renamed + @"\", @"D:\Downloads\CloudLink (1).exe", _net));
        string usual = Path.Combine(Path.GetTempPath(), ".net", "CloudLink", "g2SKVx4Kq9K8");
        Assert.Equal(usual, UnpackedCopies.Current(usual + @"\", @"D:\Downloads\CloudLink.exe", UnpackedCopies.DefaultBase));

        // A folder build or the Store package runs from the exe's own folder.
        Assert.Null(UnpackedCopies.Current(@"D:\Apps\CloudLink\", @"D:\Apps\CloudLink\CloudLink.exe", _net));
        // Anything that does not look like <base>\<exe name>\<build id> is left alone.
        Assert.Null(UnpackedCopies.Current(unpacked + @"\", @"D:\Downloads\Other.exe", _net));
        Assert.Null(UnpackedCopies.Current(Path.Combine(_net, "CloudLink", "not-a-build") + @"\", @"D:\Downloads\CloudLink.exe", _net));
        Assert.Null(UnpackedCopies.Current(Path.Combine(_net, "CloudLink", "g2SKVx4Kq9K8.old") + @"\", @"D:\Downloads\CloudLink.exe", _net));
        Assert.Null(UnpackedCopies.Current(unpacked + @"\", null, _net));
    }

    [Fact]
    public void A_copy_unpacked_anywhere_else_touches_nothing()
    {
        // DOTNET_BUNDLE_EXTRACT_BASE_DIR=D:\ makes .NET unpack to D:\CloudLink\<build id>, beside whatever the
        // user keeps in D:\CloudLink: that is not a place to clean.
        Assert.Null(UnpackedCopies.Current(@"D:\CloudLink\g2SKVx4Kq9K8\", @"D:\Downloads\CloudLink.exe", UnpackedCopies.DefaultBase));
        string elsewhere = Path.Combine(_net, "CloudLink", "g2SKVx4Kq9K8");
        Assert.Null(UnpackedCopies.Current(elsewhere + @"\", @"D:\Downloads\CloudLink.exe", UnpackedCopies.DefaultBase));
        Assert.Null(UnpackedCopies.Current(elsewhere + @"\", @"D:\Downloads\CloudLink.exe", Path.GetDirectoryName(_net)!));
        Assert.Null(UnpackedCopies.Current(elsewhere + @"\", @"D:\Downloads\CloudLink.exe", ""));
    }

    [Fact]
    public void A_folder_that_is_not_an_unpacked_build_stays_whatever_its_name()
    {
        string current = Build(@"CloudLink\AAAAAAAAAAAA", LastWeek);
        string photos = Folder(@"CloudLink\Holiday_2024", LastWeek, "IMG_0001.jpg", "IMG_0002.jpg");
        string invoices = Folder(@"CloudLink (1)\Invoices2025", LastWeek, "March.pdf");
        string empty = Folder(@"CloudLink\EmptyFolder1", LastWeek);
        string wpfBuild = Folder(@"CloudLink\7s2c-6e5J9Tz", LastWeek, "wpfgfx_cor3.dll", "PresentationNative_cor3.dll");

        var removed = UnpackedCopies.RemoveOthers(current, Now);

        Assert.Equal([wpfBuild], removed);
        Assert.True(File.Exists(Path.Combine(photos, "IMG_0001.jpg")));
        Assert.True(File.Exists(Path.Combine(invoices, "March.pdf")));
        Assert.True(Directory.Exists(empty));
        Assert.False(Directory.Exists(wpfBuild));
    }

    [Fact]
    public void Old_builds_go_and_everything_else_stays()
    {
        string current = Build(@"CloudLink\AAAAAAAAAAAA", LastWeek);
        string stale = Build(@"CloudLink\BBBBBBBBBBBB", LastWeek);
        string leftover = Build(@"CloudLink\CCCCCCCCCCCC.old", LastWeek);
        string renamedExe = Build(@"CloudLink (1)\DDDDDDDDDDDD", LastWeek);
        string recent = Build(@"CloudLink\EEEEEEEEEEEE", Now.AddMinutes(-2));
        string unpacking = Build(@"CloudLink\4f2c", LastWeek);           // a copy unpacking now: named after its process
        string notOurs = Build(@"CloudLink\Keep this one", LastWeek);
        string otherProgram = Build(@"Other\FFFFFFFFFFFF", LastWeek);
        string similarName = Build(@"CloudLinkProto\GGGGGGGGGGGG", LastWeek);

        var removed = UnpackedCopies.RemoveOthers(current, Now);

        Assert.Equal(new[] { leftover, stale, renamedExe }.Order(), removed.Order());
        foreach (string gone in removed)
        {
            Assert.False(Directory.Exists(gone));
            Assert.False(Directory.Exists(gone + ".old"));
        }
        foreach (string kept in new[] { current, recent, unpacking, notOurs, otherProgram, similarName })
            Assert.True(File.Exists(Path.Combine(kept, "CloudLink.dll")), kept);
    }

    [Fact]
    public void A_folder_a_running_program_uses_is_left_whole()
    {
        string current = Build(@"CloudLink\AAAAAAAAAAAA", LastWeek);
        string inUse = Build(@"CloudLink\BBBBBBBBBBBB", LastWeek);

        using (File.Open(Path.Combine(inUse, "pl", "CloudLink.Core.resources.dll"), FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            Assert.Empty(UnpackedCopies.RemoveOthers(current, Now));
            Assert.True(File.Exists(Path.Combine(inUse, "CloudLink.dll")));
            Assert.False(Directory.Exists(inUse + ".old"));
        }

        // Once nothing uses it, the next start removes it.
        Assert.Equal([inUse], UnpackedCopies.RemoveOthers(current, Now));
        Assert.False(Directory.Exists(inUse));
    }
}
