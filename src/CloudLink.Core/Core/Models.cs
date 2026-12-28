using System.ComponentModel;
using System.Net.Http;

namespace CloudLink.Core;

public enum HashKind { None, Md5, Sha1, Sha256, QuickXor }

/// <summary>A file or folder as the cloud service describes it.</summary>
public sealed record RemoteEntry
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public bool IsFolder { get; init; }
    public long? Size { get; init; }
    public DateTimeOffset? Modified { get; init; }
    public HashKind HashKind { get; init; }
    public byte[]? Hash { get; init; }
    /// <summary>False when the server cannot continue a partial download (Google exports).</summary>
    public bool Resumable { get; init; } = true;
    /// <summary>Set when the item exists but has no downloadable content.</summary>
    public string? SkipReason { get; init; }

    // Provider-specific addressing.
    public string? DriveId { get; init; }
    public string? ShareToken { get; init; }
    public bool IsShareRoot { get; init; }
    public string? ResourceKey { get; init; }
    public string? ExportMime { get; init; }
    public string? ExportUrl { get; init; }
}

public interface ICloudProvider
{
    string Name { get; }
    bool Matches(Uri link);
    Task<RemoteEntry> ResolveAsync(Uri link, CancellationToken ct);
    Task<IReadOnlyList<RemoteEntry>> ListAsync(RemoteEntry folder, CancellationToken ct);
    /// <summary>A fresh, authorised request for the file's content. The engine adds the Range header.</summary>
    Task<HttpRequestMessage> CreateDownloadRequestAsync(RemoteEntry file, CancellationToken ct);
    /// <summary>The server refused the current access token; get a new one next time.</summary>
    void OnUnauthorized();
}

public interface ITokenSource
{
    bool IsSignedIn { get; }
    Task<string> GetAccessTokenAsync(CancellationToken ct);
    void Invalidate();
}

public enum FileState { Waiting, Downloading, Verifying, Retrying, Done, Skipped, Failed, Canceled }

/// <summary>
/// One file of a download run. Workers update it from their own threads and never raise PropertyChanged:
/// each change only adds to a count. The window calls <see cref="Publish"/> on its own thread (its 250 ms
/// timer), which raises PropertyChanged once for whatever changed since the last call. WinUI accepts change
/// notifications on the UI thread only, and a row needs no more than four updates a second.
/// </summary>
public sealed class FileItem : INotifyPropertyChanged
{
    long _received;
    long _size = -1;
    volatile FileState _state;
    volatile string _message = "";
    int _changes;     // counted up by every change, on any thread
    int _published;   // the count when the window last heard; read and written on the window's thread only

    public required ICloudProvider Provider { get; init; }
    public required RemoteEntry Entry { get; init; }
    public required string LocalPath { get; init; }
    public required string DisplayPath { get; init; }

    public string FileName => System.IO.Path.GetFileName(DisplayPath);
    /// <summary>The folder part of the path, shown dimmed after the name.</summary>
    public string FolderText => System.IO.Path.GetDirectoryName(DisplayPath) is { Length: > 0 } dir ? "   " + dir : "";

    /// <summary>What a screen reader says for the row.</summary>
    public override string ToString() => $"{DisplayPath}, {StatusText}";

    public event PropertyChangedEventHandler? PropertyChanged;

    public long? Size
    {
        get { long s = Interlocked.Read(ref _size); return s < 0 ? null : s; }
        set { Interlocked.Exchange(ref _size, value ?? -1); Changed(); }
    }

    public long Received
    {
        get => Interlocked.Read(ref _received);
        set { Interlocked.Exchange(ref _received, value); Changed(); }
    }

    public void AddReceived(long n)
    {
        Interlocked.Add(ref _received, n);
        Changed();
    }

    public FileState State => _state;
    public string Message => _message;

    /// <summary>Safe on any thread; the window hears of it at its next <see cref="Publish"/>.</summary>
    public void Set(FileState state, string message = "")
    {
        _state = state;
        _message = message;
        Changed();
    }

    void Changed() => Interlocked.Increment(ref _changes);

    /// <summary>Set when the last failure was of a kind that another try might get past.</summary>
    public bool RetryableFailure { get; set; }

    /// <summary>Drives the colour of the status dot: ok, active, warn, error or idle.</summary>
    public string Kind => _state switch
    {
        FileState.Done => "ok",
        FileState.Downloading or FileState.Verifying => "active",
        FileState.Retrying or FileState.Skipped => "warn",
        FileState.Failed => "error",
        _ => "idle",
    };

    public bool IsProblem => _state is FileState.Failed or FileState.Skipped;
    public bool IsActive => _state is FileState.Downloading or FileState.Verifying or FileState.Retrying;
    public bool IsFinished => _state is FileState.Done or FileState.Skipped or FileState.Failed;

    public double Percent
    {
        get
        {
            if (_state == FileState.Done) return 100;
            long? size = Size;
            if (size is null or 0) return 0;
            return Math.Min(100, Received * 100.0 / size.Value);
        }
    }

    public string SizeText => Size is long s ? Format.Bytes(s) : (Received > 0 ? Format.Bytes(Received) : "");

    public string StatusText => _state switch
    {
        FileState.Waiting => L.T("Core_FileState_Waiting"),
        FileState.Downloading => Size is > 0 ? $"{Percent:0}%" : L.T("Core_FileState_Downloading"),
        FileState.Verifying => L.T("Core_FileState_Checking"),
        FileState.Retrying => _message,
        FileState.Done => _message.Length > 0 ? _message : L.T("Core_FileState_Done"),
        FileState.Skipped => L.F("Core_FileState_Skipped", _message),
        FileState.Failed => L.F("Core_FileState_Failed", _message),
        FileState.Canceled => L.T("Core_FileState_Stopped"),
        _ => "",
    };

    /// <summary>
    /// Raises PropertyChanged (for all properties) if anything changed since the last call, and says whether
    /// it did. For the window's thread only: the one that shows the row.
    /// </summary>
    public bool Publish()
    {
        int changes = Volatile.Read(ref _changes);
        if (changes == _published) return false;
        _published = changes;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(string.Empty));
        return true;
    }
}

public static class Format
{
    public static string Bytes(long n)
    {
        string[] units = ["B", "KB", "MB", "GB", "TB"];
        double v = n;
        int u = 0;
        while (v >= 1024 && u < units.Length - 1) { v /= 1024; u++; }
        // In the language of the window: 1.69 GB or 1,69 GB.
        return u == 0 ? $"{n} B" : v.ToString("0.##", L.Culture) + " " + units[u];
    }

    public static string Duration(TimeSpan t)
    {
        if (t.TotalHours >= 1) return L.F("Core_Duration_HoursMinutes", (int)t.TotalHours, t.Minutes);
        if (t.TotalMinutes >= 1) return L.F("Core_Duration_MinutesSeconds", (int)t.TotalMinutes, t.Seconds);
        return L.F("Core_Duration_Seconds", Math.Max(1, (int)t.TotalSeconds));
    }
}
