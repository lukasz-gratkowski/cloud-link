using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using CloudLink.Core;
using Microsoft.UI;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Documents;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.Windows.Storage.Pickers;
using Windows.ApplicationModel.DataTransfer;

namespace CloudLink;

public sealed partial class MainWindow : Window
{
    /// <summary>What the status card is showing.</summary>
    enum Stage { Idle, Looking, Running, Success, Problems, Stopped, Error }

    readonly Services _services = new();
    readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(250) };
    readonly IntPtr _hwnd;
    readonly Taskbar _taskbar;
    List<FileItem> _items = [];
    List<FileItem>? _listed;   // what the list shows before the All / In progress / Problems filter; null when empty
    ObservableCollection<FileItem>? _filtered;   // what In progress or Problems shows; null for All
    DownloadEngine? _engine;
    CancellationTokenSource? _cts;
    bool _busy, _downloading, _looking, _moving, _closed, _dialogOpen;
    bool _counting;   // the status card is showing the search for files, so the running count belongs under it
    int _filterSignature = -1;
    int _scanned, _ticks;
    long _lastTransferred;
    long _lastTick;
    double _speed;
    int _lastClipboardOffer;   // a hash of the clipboard text last looked at; the text itself is not kept
    Storyboard? _aurora;

    public MainWindow()
    {
        InitializeComponent();
        _hwnd = WindowPlacement.Handle(this);
        _taskbar = new Taskbar(_hwnd);
        Guard.Owner = _hwnd;
        Title = "CloudLink";   // not translated; tools\screenshots.ps1 finds the window by it
        WindowPlacement.SetIcon(this);
        WindowPlacement.CenterOnScreen(this, 980, 800, 760, 600);
        Theme.Follow(this);
        VersionText.Text = L.F("Main_Version", AppInfo.Brief);
        ShowCounts(0, 0, 0);
        string last = _services.Settings.LastFolder;
        DestinationBox.Text = KeepOutOfProgramFolder(last.Length > 0 ? last
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads"));
        _timer.Tick += (_, _) => Guard.Run(Tick);
        Activated += (_, e) =>
        {
            if (e.WindowActivationState != WindowActivationState.Deactivated) OfferClipboardLink();
        };
        AppWindow.Closing += OnClosing;
        AppWindow.Changed += (_, e) =>
        {
            // Minimised or back: motion stops and starts with it.
            if (e.DidPositionChange || e.DidSizeChange || e.DidVisibilityChange || e.DidPresenterChange) Animate();
        };
        Closed += (_, _) =>
        {
            _closed = Guard.Quiet = true;
            _timer.Stop();
        };
        Root.Loaded += OnLoaded;
        // The columns as in 1.5.1: the file name takes what is left (at least 180) until someone drags its edge,
        // then Size, Progress and Status at 90, 110 and 280. Each can be dragged wider or narrower, or to another
        // place; every start begins with these. The minimums are set by FitColumns once the headings are laid out.
        FilesList.Columns = new TableColumns(
            new TableColumn(0, L.T("Main_Column_File"), 180, 180, fills: true) { Id = "FileColumn" },
            new TableColumn(1, L.T("Main_Column_Size"), 90, 40, fills: false) { Id = "SizeColumn" },
            new TableColumn(2, L.T("Main_Column_Progress"), 110, 40, fills: false) { Id = "ProgressColumn" },
            new TableColumn(3, L.T("Main_Column_Status"), 280, 40, fills: false) { Id = "StatusColumn" });
        FilesList.HeadingsResized += (_, _) =>
        {
            FitColumns();
            FitLinkBox();
        };
        UpdateAccountButtons();
    }

    bool Minimized => AppWindow.Presenter is OverlappedPresenter { State: OverlappedPresenterState.Minimized };

    /// <summary>A second copy of CloudLink was started: this one comes forward instead.</summary>
    public void Wake()
    {
        if (_closed) return;
        if (AppWindow.Presenter is OverlappedPresenter { State: OverlappedPresenterState.Minimized } presenter) presenter.Restore();
        Activate();
        Native.SetForegroundWindow(_hwnd);
    }

    // ---- links ---------------------------------------------------------------

    List<(Uri Link, ICloudProvider Provider)> ParseLinks(string text, out string? problem)
    {
        problem = null;
        var result = new List<(Uri, ICloudProvider)>();
        foreach (string raw in text.Split(['\r', '\n', ' ', '\t'], StringSplitOptions.RemoveEmptyEntries))
        {
            string candidate = raw.Trim('<', '>', '"', '\'', ',', ';');
            if (!candidate.Contains("://")) candidate = "https://" + candidate;
            if (!Uri.TryCreate(candidate, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps)
            {
                problem = L.F("Main_Link_NotHttps", Shorten(raw));
                continue;
            }
            var provider = _services.Providers.FirstOrDefault(p => p.Matches(uri));
            if (provider is null)
            {
                problem = L.F("Main_Link_NotCloudAddress", Shorten(uri.Host));
                continue;
            }
            if (!result.Any(r => r.Item1 == uri)) result.Add((uri, provider));
        }
        return result;
    }

    static string Shorten(string s) => s.Length <= 60 ? s : s[..57] + "…";

    /// <summary>The clipboard's text, or null when it holds none or another program has it open.</summary>
    static async Task<string?> ClipboardTextAsync()
    {
        try
        {
            var content = Clipboard.GetContent();
            return content.Contains(StandardDataFormats.Text) ? await content.GetTextAsync() : null;
        }
        catch (Exception ex) when (ex is COMException or UnauthorizedAccessException) { return null; }   // another program holds the clipboard
    }

    async void OfferClipboardLink() => await Guard.RunAsync(async () =>
    {
        // The demo shows sample data only: a real link on the clipboard must never reach a documentation picture.
        if (App.Demo || _busy || LinksBox.Text.Trim().Length > 0) return;
        string? text = (await ClipboardTextAsync())?.Trim();
        if (text is null || _busy || LinksBox.Text.Trim().Length > 0) return;
        if (text.Length is 0 or > 4000 || text.GetHashCode() == _lastClipboardOffer) return;
        _lastClipboardOffer = text.GetHashCode();
        if (ParseLinks(text, out string? problem).Count > 0 && problem is null)
        {
            LinksBox.Text = text;
            if (StatusText.Text == L.T("Main_Status_Ready"))
                DetailText.Text = L.T("Main_Status_ClipboardLink");
        }
    });

    void AddLinks(string text)
    {
        text = text.Trim();
        if (text.Length == 0) return;
        string existing = LinksBox.Text.TrimEnd();
        LinksBox.Text = existing.Length == 0 ? text : existing + Environment.NewLine + text;
        LinksBox.SelectionStart = LinksBox.Text.Length;
    }

    async void Paste_Click(object sender, RoutedEventArgs e) => await Guard.RunAsync(async () =>
    {
        if (await ClipboardTextAsync() is { } text) AddLinks(text);
    });

    void Root_DragOver(object sender, DragEventArgs e)
    {
        e.AcceptedOperation = !_busy && e.DataView.Contains(StandardDataFormats.Text) ? DataPackageOperation.Copy : DataPackageOperation.None;
        e.Handled = true;
    }

    async void Root_Drop(object sender, DragEventArgs e) => await Guard.RunAsync(async () =>
    {
        if (_busy || !e.DataView.Contains(StandardDataFormats.Text)) return;
        // The text is read asynchronously; the deferral keeps the drop open until it has been.
        var deferral = e.GetDeferral();
        string text;
        try { text = await e.DataView.GetTextAsync(); }
        finally { deferral.Complete(); }
        if (!_busy && text.Length <= 4000) AddLinks(text);
    });

    void LinksBox_TextChanged(object sender, TextChangedEventArgs e) =>
        LinksHint.Visibility = LinksBox.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;

    async void Browse_Click(object sender, RoutedEventArgs e) => await Guard.RunAsync(async () =>
    {
        // The dialog runs a message loop of its own; it opens once the click has been dealt with.
        await Task.Yield();
        var picker = new FolderPicker(AppWindow.Id) { Title = L.T("Main_Browse_DialogTitle") };
        // Where WPF's dialog started: the folder in the box, or (as the prototype did) Downloads.
        if (Directory.Exists(DestinationBox.Text)) picker.SuggestedFolder = DestinationBox.Text;
        else picker.SuggestedStartLocation = PickerLocationId.Downloads;
        if (await picker.PickSingleFolderAsync() is { } chosen) DestinationBox.Text = chosen.Path;
    });

    void OpenFolder_Click(object sender, RoutedEventArgs e)
    {
        string path = DestinationBox.Text.Trim();
        // By full path: a bare "explorer.exe" would first be looked for next to CloudLink, where downloads may land.
        string explorer = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe");
        if (Directory.Exists(path)) Process.Start(new ProcessStartInfo(explorer) { ArgumentList = { path } });
        else if (!_busy) Say(Stage.Idle, L.T("Main_Status_NoFolderYet"), L.T("Main_Status_NoFolderYetDetail"));
    }

    // ---- accounts ------------------------------------------------------------

    void UpdateAccountButtons()
    {
        var s = _services.Settings;
        bool microsoft = _services.MicrosoftAuth.IsSignedIn, google = _services.GoogleAuth.IsSignedIn;
        bool googleKey = s.GoogleApiKey.Trim().Length > 0;
        MicrosoftText.Text = microsoft ? (s.MicrosoftAccount.Length > 0 ? s.MicrosoftAccount : L.T("Main_Account_MicrosoftSignedIn"))
            : s.HasMicrosoftClientId ? L.T("Main_Account_MicrosoftSignIn") : L.T("Main_Account_MicrosoftSetUp");
        MicrosoftDot.Kind = microsoft ? "ok" : "idle";
        Tip(MicrosoftButton, microsoft ? L.T("Main_Account_MicrosoftSignedInTip")
            : s.HasMicrosoftClientId ? L.T("Main_Account_MicrosoftSignInTip")
            : L.T("Main_Account_MicrosoftSetUpTip"));
        AutomationProperties.SetName(MicrosoftButton, microsoft
            ? L.F("Main_Account_MicrosoftSignedInName", MicrosoftText.Text) : L.T("Main_Account_MicrosoftNotSignedInName"));
        GoogleText.Text = google ? (s.GoogleAccount.Length > 0 ? s.GoogleAccount : L.T("Main_Account_GoogleSignedIn"))
            : googleKey ? L.T("Main_Account_GooglePublicOnly") : L.T("Main_Account_GoogleSetUp");
        GoogleDot.Kind = google ? "ok" : googleKey ? "warn" : "idle";
        Tip(GoogleButton, google ? L.T("Main_Account_GoogleSignedInTip")
            : googleKey ? L.T("Main_Account_GooglePublicOnlyTip")
            : L.T("Main_Account_GoogleSetUpTip"));
        AutomationProperties.SetName(GoogleButton, google
            ? L.F("Main_Account_GoogleSignedInName", GoogleText.Text) : L.F("Main_Account_GoogleName", GoogleText.Text));
    }

    /// <summary>
    /// A tooltip, which screen readers also read as the control's help text. WPF gave them the tooltip by itself;
    /// WinUI does not.
    /// </summary>
    static void Tip(FrameworkElement element, string text)
    {
        ToolTipService.SetToolTip(element, text);
        AutomationProperties.SetHelpText(element, text);
    }

    async void Microsoft_Click(object sender, RoutedEventArgs e) => await Guard.RunAsync(async () =>
    {
        if (_busy || _dialogOpen) return;
        if (_services.MicrosoftAuth.IsSignedIn)
        {
            if (Ask(L.T("Main_Ask_SignOutMicrosoft")))
            {
                _services.MicrosoftAuth.SignOut();
                _services.Settings.MicrosoftAccount = "";
                _services.Settings.Save();
                UpdateAccountButtons();
            }
            return;
        }
        if (!await MicrosoftConfiguredAsync()) return;
        await RunSignInAsync(ct => SignInMicrosoftAsync(ct));
    });

    static string MicrosoftSetupReason => L.T("Main_Settings_MicrosoftSetupReason");

    /// <summary>Whether there is an application ID to sign in to Microsoft with, offering Settings if not.</summary>
    async Task<bool> MicrosoftConfiguredAsync()
    {
        if (_services.Settings.HasMicrosoftClientId) return true;
        await ShowSettingsAsync(MicrosoftSetupReason);
        return _services.Settings.HasMicrosoftClientId;
    }

    async void Google_Click(object sender, RoutedEventArgs e) => await Guard.RunAsync(async () =>
    {
        if (_busy || _dialogOpen) return;
        if (_services.GoogleAuth.IsSignedIn)
        {
            if (Ask(L.T("Main_Ask_SignOutGoogle")))
            {
                _services.GoogleAuth.SignOut();
                _services.Settings.GoogleAccount = "";
                _services.Settings.Save();
                UpdateAccountButtons();
            }
            return;
        }
        if (!GoogleSignInConfigured())
        {
            await ShowSettingsAsync(L.T("Main_Settings_GoogleSignInReason"));
            if (!GoogleSignInConfigured()) return;
        }
        await RunSignInAsync(SignInGoogleAsync);
    });

    bool GoogleSignInConfigured() =>
        _services.Settings.GoogleClientId.Trim().Length > 0 && _services.Settings.GoogleClientSecret.Trim().Length > 0;

    async Task RunSignInAsync(Func<CancellationToken, Task> signIn)
    {
        SetBusy(true);
        _cts = new CancellationTokenSource();
        try
        {
            await signIn(_cts.Token);
            Say(Stage.Idle, L.T("Main_Status_SignedIn"), L.T("Main_Status_PasteHint"));
        }
        catch (OperationCanceledException) when (_cts?.IsCancellationRequested == true)
        {
            Say(Stage.Idle, L.T("Main_Status_SignInStopped"), L.T("Main_Status_NothingChanged"));
        }
        catch (Exception ex)
        {
            Log.Write("Sign-in: " + ex);
            Say(Stage.Error, L.T("Main_Status_SignInFailed"), Errors.Describe(ex));
        }
        finally
        {
            if (!_closed) SetBusy(false);
        }
    }

    /// <param name="why">A sentence, shown first, on why the sign-in is asked for when that is not obvious.</param>
    async Task SignInMicrosoftAsync(CancellationToken ct, string? why = null)
    {
        Say(Stage.Looking, L.T("Main_Status_WaitingMicrosoft"), why is null
            ? L.T("Main_Status_WaitingMicrosoftDetail") : L.F("Main_Status_WaitingMicrosoftDetailWhy", why));
        await _services.MicrosoftAuth.SignInAsync(ct);
        Wake();   // the browser had the screen; CloudLink comes back to the front
        try { _services.Settings.MicrosoftAccount = await _services.OneDrive.GetAccountNameAsync(ct); }
        catch (CloudException ex) { Log.Write("Account name: " + ex.Message); }
        _services.Settings.Save();
        UpdateAccountButtons();
    }

    async Task SignInGoogleAsync(CancellationToken ct)
    {
        Say(Stage.Looking, L.T("Main_Status_WaitingGoogle"), L.T("Main_Status_WaitingGoogleDetail"));
        await _services.GoogleAuth.SignInAsync(ct);
        Wake();
        try { _services.Settings.GoogleAccount = await _services.GoogleDrive.GetAccountNameAsync(ct); }
        catch (CloudException ex) { Log.Write("Account name: " + ex.Message); }
        _services.Settings.Save();
        UpdateAccountButtons();
    }

    /// <summary>Whether the link is tried without a sign-in first, as a work or school link shared with anyone can be.</summary>
    bool MayOpenWithoutSignIn((Uri Link, ICloudProvider Provider) l) =>
        ReferenceEquals(l.Provider, _services.OneDrive) && _services.OneDrive.MayOpenWithoutSignIn(l.Link);

    /// <summary>Makes sure the service behind a link can be reached, signing in if that is what is missing.</summary>
    /// <param name="why">Shown with the Microsoft sign-in when it is asked for in the middle of a run.</param>
    async Task<bool> EnsureAccessAsync(ICloudProvider provider, CancellationToken ct, string? why = null)
    {
        if (provider == _services.OneDrive)
        {
            if (!await MicrosoftConfiguredAsync()) return false;
            if (!await StoredSignInWorksAsync(_services.MicrosoftAuth, ct)) await SignInMicrosoftAsync(ct, why);
            return true;
        }
        bool hadGoogleSignIn = _services.GoogleAuth.IsSignedIn;
        if (await StoredSignInWorksAsync(_services.GoogleAuth, ct)) return true;
        if (hadGoogleSignIn && GoogleSignInConfigured())
        {
            // It was there and Google no longer accepts it: ask again rather than quietly fall back to
            // the API key, which would turn private links into "not found".
            await SignInGoogleAsync(ct);
            return true;
        }
        if (_services.GoogleDrive.CanWork) return true;
        if (!GoogleSignInConfigured())
        {
            await ShowSettingsAsync(L.T("Main_Settings_GoogleSetupReason"));
            if (_services.GoogleDrive.CanWork) return true;
            if (!GoogleSignInConfigured()) return false;
        }
        await SignInGoogleAsync(ct);
        return true;
    }

    /// <summary>
    /// Tries the stored sign-in before the work starts. One that the service no longer accepts (revoked,
    /// expired, or made through a different application ID) is dropped here, so the user is asked to sign
    /// in now rather than seeing every file fail later.
    /// </summary>
    static async Task<bool> StoredSignInWorksAsync(OAuthSession auth, CancellationToken ct)
    {
        if (!auth.IsSignedIn) return false;
        try
        {
            await auth.GetAccessTokenAsync(ct);
            return true;
        }
        catch (SignInRequiredException)
        {
            return false;
        }
        catch (Exception ex) when (!ct.IsCancellationRequested && Errors.IsTransient(ex))
        {
            // Not an answer about the sign-in. The listing that follows retries and reports it properly.
            return true;
        }
    }

    async void Settings_Click(object sender, RoutedEventArgs e) => await Guard.RunAsync(async () =>
    {
        if (!_busy) await ShowSettingsAsync(null);
    });

    /// <summary>Settings, modal; then whatever the changes mean for the sign-ins, as WPF did after ShowDialog.</summary>
    async Task ShowSettingsAsync(string? reason)
    {
        if (_dialogOpen) return;
        var settings = _services.Settings;
        string microsoftBefore = settings.EffectiveMicrosoftClientId, googleBefore = settings.GoogleClientId.Trim();
        _dialogOpen = true;
        try { await new SettingsWindow(settings, reason).ShowAsync(this, modal: true); }
        finally { _dialogOpen = false; }
        if (_closed) return;

        // A sign-in belongs to the application it was made through, so a changed ID ends it, on disk too.
        if (!string.Equals(microsoftBefore, settings.EffectiveMicrosoftClientId, StringComparison.OrdinalIgnoreCase))
        {
            _services.MicrosoftAuth.SignOut();
            settings.MicrosoftAccount = "";
        }
        if (googleBefore != settings.GoogleClientId.Trim())
        {
            _services.GoogleAuth.SignOut();
            settings.GoogleAccount = "";
        }
        settings.Save();
        UpdateAccountButtons();
    }

    async void Help_Click(object sender, RoutedEventArgs e) => await Guard.RunAsync(OpenHelpAsync);

    /// <summary>Help, modal, at any time (it stays available while a download runs).</summary>
    async Task OpenHelpAsync()
    {
        if (_dialogOpen) return;
        _dialogOpen = true;
        try { await new HelpWindow().ShowAsync(this, modal: true); }
        finally { _dialogOpen = false; }
    }

    // ---- keyboard: F1, Esc and Enter, as WPF's KeyBindings and IsDefault had them ----

    async void Help_Invoked(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
    {
        args.Handled = true;
        await Guard.RunAsync(OpenHelpAsync);
    }

    void Stop_Invoked(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
    {
        if (!_busy) return;
        args.Handled = true;
        Cancel_Click(CancelButton, new RoutedEventArgs());
    }

    /// <summary>
    /// Enter presses Download from anywhere a key press means nothing else: not in the link box, where it starts
    /// a new line, and not on a button, which presses itself.
    /// </summary>
    void Enter_Invoked(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
    {
        var focused = FocusManager.GetFocusedElement(Root.XamlRoot);
        if (ReferenceEquals(focused, LinksBox) || focused is ButtonBase and not RadioButton || focused is Hyperlink) return;
        if (StartButton.Visibility != Visibility.Visible || !StartButton.IsEnabled) return;
        args.Handled = true;
        Start_Click(StartButton, new RoutedEventArgs());
    }

    // ---- download ------------------------------------------------------------

    async void Start_Click(object sender, RoutedEventArgs e) => await Guard.RunAsync(StartAsync);

    async Task StartAsync()
    {
        if (_busy || _dialogOpen) return;
        var links = ParseLinks(LinksBox.Text, out string? problem);
        if (problem is not null || links.Count == 0)
        {
            Say(Stage.Error, problem is null ? L.T("Main_Status_NoLinkYet") : L.T("Main_Status_LinkUnusable"),
                problem ?? L.T("Main_Status_NoLinkYetDetail"));
            LinksBox.Focus(FocusState.Programmatic);
            return;
        }

        string destination = DestinationBox.Text.Trim();
        try
        {
            // A packaged app has no working directory worth resolving a relative name against.
            if (!Path.IsPathFullyQualified(destination))
                throw new ArgumentException(L.T("Main_Folder_NotFullPath"));
            destination = KeepOutOfProgramFolder(Path.GetFullPath(destination));
            if (AppPackage.IsPackaged && AppPaths.IsUnderAppData(destination))
                throw new ArgumentException(L.T("Main_Folder_UnderAppData"));
            Directory.CreateDirectory(destination);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            Say(Stage.Error, L.T("Main_Status_FolderUnusable"), ex.Message);
            DestinationBox.Focus(FocusState.Programmatic);
            return;
        }
        DestinationBox.Text = destination;
        _services.Settings.LastFolder = destination;
        _services.Settings.Save();

        SetBusy(true);
        _cts = new CancellationTokenSource();
        var ct = _cts.Token;
        var engine = _engine = new DownloadEngine(_services.DownloadClient) { Parallelism = _services.Settings.ParallelDownloads };
        _items = [];
        FilterAll.IsChecked = true;
        Show(null);
        StatsPanel.Visibility = Visibility.Collapsed;
        CountText.Text = L.T("Main_Files_Caption");
        SetProgress(0, animate: false);
        Native.PreventSleep(true);

        string step = L.T("Main_Status_SignInFailed");
        object? opening = null;   // the service whose link is being looked through
        try
        {
            // A work or school link shared with anyone who has it opens without an account, as it does
            // in a private browser window; the sign-in is asked for only if such a link turns out not to.
            foreach (var provider in links.Where(l => !MayOpenWithoutSignIn(l)).Select(l => l.Provider).Distinct())
            {
                Say(Stage.Looking, L.T("Main_Status_CheckingSignIn"), "");
                if (!await EnsureAccessAsync(provider, ct))
                {
                    Say(Stage.Error, L.F("Main_Status_NotSetUp", provider.Name), L.T("Main_Status_NotSetUpDetail"));
                    return;
                }
            }

            _scanned = 0;
            step = L.T("Main_Status_LinkNotOpened");
            SayLooking();
            var found = new List<FileItem>();
            var roots = new HashSet<string>();
            foreach (var (link, provider) in links)
            {
                opening = provider;
                int foundBefore = found.Count;
                string[] rootsBefore = [.. roots];
                Task Scan() => Task.Run(() => engine.ScanAsync(provider, link, destination, item =>
                {
                    lock (found) found.Add(item);
                    Interlocked.Increment(ref _scanned);
                }, ct, roots), ct);
                try
                {
                    await Scan();
                }
                catch (SignInRequiredException) when (MayOpenWithoutSignIn((link, provider)) && !ct.IsCancellationRequested)
                {
                    Log.Write("The link needs a Microsoft sign-in after all.");
                    // The second look finds again whatever the first one found, so this link starts from nothing.
                    lock (found) found.RemoveRange(foundBefore, found.Count - foundBefore);
                    roots.IntersectWith(rootsBefore);
                    Interlocked.Exchange(ref _scanned, foundBefore);
                    step = L.T("Main_Status_SignInFailed");
                    if (!await EnsureAccessAsync(provider, ct, L.T("Main_Status_NeedsMicrosoftSignIn")))
                    {
                        Say(Stage.Error, L.F("Main_Status_NotSetUp", provider.Name), L.T("Main_Status_NotSetUpDetail"));
                        return;
                    }
                    step = L.T("Main_Status_LinkNotOpened");
                    SayLooking();
                    await Scan();
                }
            }

            // The same file reached through two links is downloaded once.
            _items = found.GroupBy(f => f.LocalPath, StringComparer.OrdinalIgnoreCase).Select(g => g.First())
                .OrderBy(f => f.DisplayPath, StringComparer.CurrentCultureIgnoreCase).ToList();
            Show(_items);
            CountText.Text = L.P("Main_FileCount", _items.Count);

            if (_items.Count == 0)
            {
                Say(Stage.Problems, L.T("Main_Status_LinkEmpty"), L.T("Main_Status_LinkEmptyDetail"));
                return;
            }
            string room = await Task.Run(() => HasRoom(destination, out string why) ? "" : why, ct);
            if (room.Length > 0)
            {
                Say(Stage.Error, L.T("Main_Status_NoRoom"), room);
                return;
            }

            _lastTransferred = 0;
            _lastTick = Stopwatch.GetTimestamp();
            _speed = 0;
            step = L.T("Main_Status_DownloadProblem");
            Say(Stage.Running, L.T("Main_Status_Starting"), "");
            PercentText.Text = "0%";
            StatsPanel.Visibility = Visibility.Visible;
            _downloading = true;
            var items = _items;
            await Task.Run(() => engine.DownloadAllAsync(items, ct), ct);
            if (!_closed) ShowOutcome();
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            foreach (var item in _items.Where(i => i.IsActive)) item.Set(FileState.Canceled);
            if (_closed) return;
            Tick();
            _downloading = false;
            Say(Stage.Stopped, L.T("Main_Status_Stopped"), L.T("Main_Status_StoppedDetail"));
            StartText.Text = L.T("Main_Continue");
        }
        catch (Exception ex)
        {
            Log.Write("Run failed: " + ex);
            _downloading = false;
            if (_closed) return;
            // "Not found" from Google Drive without a sign-in is what a private link looks like to an API key.
            bool privateForKey = ex is CloudException { StatusCode: 404 }
                && ReferenceEquals(opening, _services.GoogleDrive) && !_services.GoogleAuth.IsSignedIn;
            // A failure on the guest route says nothing about the signed-in account, whoever is signed in.
            bool noAccount = ex is CloudException { WithoutAccount: true }
                || ReferenceEquals(opening, _services.OneDrive) && !_services.MicrosoftAuth.IsSignedIn;
            // An answer on the guest route that is neither a refusal nor a passing fault: an account may still open the link.
            bool accountMayHelp = ex is CloudException { WithoutAccount: true, Transient: false, StatusCode: not (403 or 404) }
                && !_services.MicrosoftAuth.IsSignedIn;
            // The reason, then what may help: one sentence each, put together in the language's own order.
            string reason = Errors.Describe(ex).TrimEnd('.');
            string detail = accountMayHelp
                ? L.F("Main_Error_AccountMayHelp", reason)
                : ex is not CloudException { StatusCode: 403 or 404 } ? reason + "."
                : privateForKey
                    ? L.F("Main_Error_PrivateForKey", reason)
                    : noAccount
                        ? L.F("Main_Error_CheckLinkInBrowser", reason)
                        : L.F("Main_Error_CheckLinkAllowed", reason);
            // A stored sign-in that could not be renewed is a sign-in problem wherever in the run it shows.
            string headline = ex is CloudException { AtSignIn: true } ? L.T("Main_Status_SignInFailed") : step;
            Say(Stage.Error, headline, detail);
        }
        finally
        {
            _downloading = false;
            // Same thread as the call that asked Windows to stay awake.
            Native.PreventSleep(false);
            if (!_closed)
            {
                // The last changes of the run, however it ended; the timer that shows them stops below.
                foreach (var item in _items) item.Publish();
                UpdateAccountButtons();
                SetBusy(false);
            }
        }
    }

    /// <summary>
    /// Files from a share must never land beside CloudLink.exe, where Windows would load a planted
    /// DLL or program from. If that folder is chosen, a "CloudLink" subfolder is used instead.
    /// </summary>
    static string KeepOutOfProgramFolder(string folder)
    {
        string own = Path.TrimEndingDirectorySeparator(Path.GetFullPath(AppContext.BaseDirectory));
        string exe = Path.GetDirectoryName(Environment.ProcessPath ?? "") ?? own;
        string chosen = Path.TrimEndingDirectorySeparator(folder);
        bool same = chosen.Equals(own, StringComparison.OrdinalIgnoreCase) || chosen.Equals(exe, StringComparison.OrdinalIgnoreCase);
        return same ? Path.Combine(chosen, "CloudLink") : folder;
    }

    bool HasRoom(string destination, out string message)
    {
        message = "";
        try
        {
            long needed = _items.Where(i => i.Entry.SkipReason is null && !File.Exists(i.LocalPath)).Sum(i => i.Size ?? 0);
            foreach (var item in _items)
            {
                var part = new FileInfo(item.LocalPath + ".part");
                if (part.Exists) needed -= Math.Min(part.Length, item.Size ?? 0);
            }
            long free = new DriveInfo(Path.GetPathRoot(destination)!).AvailableFreeSpace;
            if (needed <= free) return true;
            message = L.F("Main_Status_NoRoomDetail", Format.Bytes(needed), Format.Bytes(free), Path.GetPathRoot(destination));
            return false;
        }
        catch (Exception ex) when (ex is IOException or ArgumentException or UnauthorizedAccessException)
        {
            return true;   // network shares and the like: free space unknown, let the download find out
        }
    }

    void ShowOutcome()
    {
        Tick();
        _downloading = false;
        int done = _items.Count(i => i.State == FileState.Done);
        int failed = _items.Count(i => i.State == FileState.Failed);
        int skipped = _items.Count(i => i.State == FileState.Skipped);
        long bytes = _items.Where(i => i.State == FileState.Done).Sum(i => i.Size ?? 0);
        StartText.Text = L.T("Main_Download");

        if (failed == 0 && skipped == 0)
        {
            SetProgress(100);
            Say(Stage.Success, L.P("Main_Outcome_Done", done), L.F("Main_Outcome_DoneDetail", Format.Bytes(bytes)));
            return;
        }

        var parts = new List<string> { L.P("Main_Outcome_DownloadedOf", _items.Count, done) };
        if (failed > 0) parts.Add(L.P("Main_Outcome_Failed", failed));
        if (skipped > 0) parts.Add(L.P("Main_Outcome_CannotDownload", skipped));
        string summary = string.Join(", ", parts);
        Say(failed > 0 ? Stage.Error : Stage.Problems, failed > 0 ? L.T("Main_Outcome_Problems") : L.T("Main_Outcome_Skipped"),
            failed > 0 ? L.F("Main_Outcome_ProblemsDetail", summary) : L.F("Main_Outcome_SkippedDetail", summary));
        if (failed > 0) StartText.Text = L.T("Main_TryAgain");
        FilterProblems.IsChecked = true;
        RefreshFilter();
    }

    void Cancel_Click(object sender, RoutedEventArgs e)
    {
        _cts?.Cancel();
        StatusText.Text = L.T("Main_Status_Stopping");
        DetailText.Text = L.T("Main_Status_StoppingDetail");
    }

    void Tick()
    {
        if (_closed) return;
        _ticks++;
        bool stopping = _cts?.IsCancellationRequested == true;
        if (!_downloading || _engine is null)
        {
            if (_busy && _counting && _scanned > 0 && !stopping)
                DetailText.Text = L.P("Main_Status_FoundSoFar", _scanned);
            return;
        }

        long received = 0, total = 0;
        int finished = 0, done = 0, problems = 0, active = 0;
        foreach (var item in _items)
        {
            // The workers only note their changes; the row hears of them here, on the window's thread.
            item.Publish();
            if (item.IsActive) active++;
            if (item.IsFinished) finished++;
            if (item.State == FileState.Done) done++;
            if (item.IsProblem) problems++;
            if (item.State == FileState.Skipped) continue;
            long r = item.Received;
            received += r;
            total += Math.Max(item.Size ?? 0, r);
        }

        long now = Stopwatch.GetTimestamp();
        double seconds = Stopwatch.GetElapsedTime(_lastTick, now).TotalSeconds;
        if (seconds >= 1)
        {
            long transferred = _engine.BytesTransferred;
            double current = (transferred - _lastTransferred) / seconds;
            _speed = _speed <= 0 ? current : _speed * 0.7 + current * 0.3;
            _lastTransferred = transferred;
            _lastTick = now;
        }

        double fraction = total > 0 ? Math.Min(1, (double)received / total) : (double)finished / Math.Max(1, _items.Count);
        string percent = $"{Math.Floor(fraction * 100):0}%";
        SetProgress(fraction * 100);
        PercentText.Text = percent;
        _taskbar.ProgressValue = fraction;
        Title = $"{percent} - CloudLink";
        ShowCounts(done, _items.Count - finished, problems);

        // The In progress and Problems views change as files move on; keep them current without churning.
        int signature = FilterAll.IsChecked == true ? -1 : HashCode.Combine(finished, problems, active);
        if (signature != _filterSignature && _ticks % 4 == 0)
        {
            _filterSignature = signature;
            if (signature != -1) RefreshFilter();
        }

        if (!_busy || stopping) return;
        StatusText.Text = L.F("Main_Status_Downloading", Format.Bytes(received), Format.Bytes(total));
        string speed = _speed > 0 ? Format.Bytes((long)_speed) + "/s" : L.T("Main_Status_Connecting");
        DetailText.Text = _speed > 1024 && total > received
            ? L.F("Main_Status_SpeedTimeLeft", speed, Format.Duration(TimeSpan.FromSeconds((total - received) / _speed)))
            : speed;
    }

    /// <summary>The counters under the progress bar: files done, still to go, and with a problem.</summary>
    void ShowCounts(long done, long left, long problems)
    {
        StatDone.Text = L.P("Main_Stat_Done", done);
        StatLeft.Text = L.P("Main_Stat_ToGo", left);
        StatProblems.Text = L.P("Main_Stat_Problems", problems);
    }

    /// <summary>Lists <paramref name="items"/> (null: none, and the empty-list picture instead) through the current filter.</summary>
    void Show(List<FileItem>? items)
    {
        _listed = items;
        EmptyState.Visibility = items is { Count: > 0 } ? Visibility.Collapsed : Visibility.Visible;
        if (items is null) { _filtered = null; FilesList.ItemsSource = null; }
        else ApplyFilter();
    }

    void Filter_Click(object sender, RoutedEventArgs e) => ApplyFilter();

    /// <summary>
    /// WinUI's collection view has no filter, so the list is given the files that pass it, as a new list when
    /// the files or the filter change. Problems and In progress follow the rows' current states; All is the
    /// list itself.
    /// </summary>
    void ApplyFilter()
    {
        if (_listed is null) return;
        _filtered = Filter() is { } passes ? new ObservableCollection<FileItem>(_listed.Where(passes)) : null;
        FilesList.ItemsSource = (object?)_filtered ?? _listed;
    }

    /// <summary>
    /// While files move on, the In progress or Problems view is brought up to date in place: only the rows
    /// that leave it or join it are taken out or put in, so the others keep their selection and keyboard
    /// focus, as with WPF's Refresh. A new list would make the ListView start again from nothing.
    /// </summary>
    void RefreshFilter()
    {
        if (_listed is not null && _filtered is not null && Filter() is { } passes)
            ListUpdate.Match(_filtered, _listed.Where(passes).ToList());
        else
            ApplyFilter();
    }

    /// <summary>Which files the chosen view shows; null for All.</summary>
    Func<FileItem, bool>? Filter() =>
        FilterProblems.IsChecked == true ? i => i.IsProblem
        : FilterActive.IsChecked == true ? i => i.IsActive
        : null;

    /// <summary>
    /// The link box is 62 DIPs high, as in 1.5.1: room for two lines of links, or of its hint, at Windows' usual
    /// text size. With a larger text size it grows to keep two lines, and the hint may take both.
    /// </summary>
    void FitLinkBox()
    {
        if (_closed) return;
        var twoLines = new TextBlock { Text = "A\nA", FontFamily = LinksBox.FontFamily, FontSize = LinksBox.FontSize };
        twoLines.Measure(new Windows.Foundation.Size(double.PositiveInfinity, double.PositiveInfinity));
        // At the usual size two lines take about 37 of the 62 DIPs; the rest is the box's border and padding.
        LinksBox.Height = Math.Max(62, Math.Ceiling(twoLines.DesiredSize.Height + 22));
        LinksHint.MaxHeight = LinksBox.Height - 7;   // below its top margin of 6 and inside the bottom border
    }

    /// <summary>
    /// Runs when the headings are first laid out and whenever their text grows or shrinks, which is when
    /// Windows' text size changes (Settings, Accessibility, Text size). The Size and Progress columns are 90 and
    /// 110 DIPs wide, as in 1.5.1, which is enough at Windows' usual text size. WinUI draws text larger when the
    /// text size is raised (WPF did not), so these two grow to fit their headings and the widest size there can
    /// be, in the header and in every row alike; the file name gives up the room. They never get narrower than
    /// in 1.5.1 unless someone drags them narrower, and no column can be dragged narrower than its heading.
    /// A width someone chose is kept (TableColumns.Fit).
    /// </summary>
    void FitColumns()
    {
        if (_closed || FilesList.HeaderRow is not { } header) return;
        if (header.HeadingText(0) is not { } file || header.HeadingText(1) is not { } size
            || header.HeadingText(2) is not { } progress || header.HeadingText(3) is not { } status) return;
        // 1023.99 MB is as wide as a size gets: Format.Bytes moves on to the next unit at 1024.
        double sizeWidth = Math.Max(TextWidth(size, size.Text) + 12, TextWidth(size, Format.Bytes(1_073_731_011)) + 13);
        double progressWidth = TextWidth(progress, progress.Text) + 12;
        const double gap = 4;   // between the text and the next column's line
        double Least(TextBlock heading) => Math.Ceiling(TextWidth(heading, heading.Text) + 12 + gap);
        FilesList.Columns.Fit(0, 180, Math.Max(180, Least(file)));
        FilesList.Columns.Fit(1, Math.Max(90, Math.Ceiling(sizeWidth + gap)), Least(size));
        FilesList.Columns.Fit(2, Math.Max(110, Math.Ceiling(progressWidth + gap)), Least(progress));
        FilesList.Columns.Fit(3, 280, Least(status));
    }

    /// <summary>How wide <paramref name="text"/> is in the font of <paramref name="like"/>, at Windows' text size.</summary>
    static double TextWidth(TextBlock like, string text)
    {
        var probe = new TextBlock { Text = text, FontFamily = like.FontFamily, FontSize = like.FontSize, FontWeight = like.FontWeight };
        probe.Measure(new Windows.Foundation.Size(double.PositiveInfinity, double.PositiveInfinity));
        return probe.DesiredSize.Width;
    }

    // ---- status card ---------------------------------------------------------

    /// <summary>The search for files. The timer puts the running count under this headline and under no other.</summary>
    void SayLooking()
    {
        Say(Stage.Looking, L.T("Main_Status_Looking"), L.T("Main_Status_LookingDetail"));
        _counting = true;
    }

    /// <summary>Sets the headline, the explanation under it, and everything that signals the stage.</summary>
    void Say(Stage stage, string headline, string detail)
    {
        StatusText.Text = headline;
        DetailText.Text = detail;
        _counting = false;
        _looking = stage == Stage.Looking;
        _moving = stage is Stage.Looking or Stage.Running;
        // Tell screen readers that the headline changed.
        (FrameworkElementAutomationPeer.FromElement(StatusText) ?? FrameworkElementAutomationPeer.CreatePeerForElement(StatusText))
            ?.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);

        BadgeGlyph.Visibility = PercentText.Visibility = CheckMark.Visibility = Visibility.Collapsed;
        bool solid = stage is Stage.Success or Stage.Error or Stage.Problems;
        BadgeFill.Kind = stage switch
        {
            Stage.Success => "ok",
            Stage.Error => "error",
            Stage.Problems => "warn",
            _ => "track",
        };
        if (solid) BadgeGlyph.Foreground = new SolidColorBrush(Colors.White);
        else BadgeGlyph.ClearValue(TextBlock.ForegroundProperty);

        switch (stage)
        {
            case Stage.Running:
                PercentText.Visibility = Visibility.Visible;
                break;
            case Stage.Success:
                CheckMark.Visibility = Visibility.Visible;
                break;
            default:
                BadgeGlyph.Text = stage switch
                {
                    Stage.Looking => "\uE721",
                    Stage.Stopped => "\uE769",
                    Stage.Error => "\uE783",
                    Stage.Problems => "\uE7BA",
                    _ => "\uE896",
                };
                BadgeGlyph.Visibility = Visibility.Visible;
                break;
        }

        OverallBar.IsIndeterminate = _looking;
        Animate();

        _taskbar.ProgressState = stage switch
        {
            Stage.Looking => Taskbar.State.Indeterminate,
            Stage.Running => Taskbar.State.Normal,
            Stage.Stopped => Taskbar.State.Paused,
            Stage.Error => Taskbar.State.Error,
            _ => Taskbar.State.None,
        };

        if (solid) Celebrate(stage == Stage.Success);
    }

    /// <summary>
    /// The overall bar. As in WPF, a new value glides in over 350 ms, slowing down at the end, unless animations
    /// are off (Windows' setting, a remote session, demo mode); the start of a run and the demo set it at once.
    /// </summary>
    void SetProgress(double value, bool animate = true) => OverallBar.Show(value, animate && Theme.Motion);

    /// <summary>The badge pops, and on success the tick draws itself.</summary>
    void Celebrate(bool success)
    {
        if (!Theme.Motion) return;
        var pop = new Storyboard();
        foreach (string axis in new[] { "ScaleX", "ScaleY" })
        {
            var grow = new DoubleAnimation
            {
                From = 0.6, To = 1, Duration = TimeSpan.FromMilliseconds(450),
                EasingFunction = new BackEase { Amplitude = 0.6, EasingMode = EasingMode.EaseOut },
            };
            Storyboard.SetTarget(grow, BadgeScale);
            Storyboard.SetTargetProperty(grow, axis);
            pop.Children.Add(grow);
        }
        if (success)
        {
            // Half a second, once: the only animation here that the window's thread draws.
            var draw = new DoubleAnimation
            {
                From = 10, To = 0, Duration = TimeSpan.FromMilliseconds(500), BeginTime = TimeSpan.FromMilliseconds(150),
                EnableDependentAnimation = true,
            };
            Storyboard.SetTarget(draw, CheckMark);
            Storyboard.SetTargetProperty(draw, "StrokeDashOffset");
            pop.Children.Add(draw);
        }
        pop.Begin();
    }

    /// <summary>Motion means work: it runs while something is in progress and the window can be seen.</summary>
    void Animate()
    {
        if (_closed) return;
        bool moving = _moving && !Minimized;
        OverallBar.IsShimmering = moving && Theme.Motion;
        Aurora(moving);
    }

    /// <summary>Lets the light behind the header drift while work is going on, and rest otherwise.</summary>
    void Aurora(bool moving)
    {
        if (!moving || !Theme.Motion)
        {
            _aurora?.Stop();
            _aurora = null;
            return;
        }
        if (_aurora is not null) return;
        // Transforms move on the composition thread, not the window's.
        DoubleAnimation Drift(TranslateTransform target, string property, double to, double seconds)
        {
            var drift = new DoubleAnimation
            {
                From = 0, To = to, Duration = TimeSpan.FromSeconds(seconds),
                AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever,
                EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut },
            };
            Storyboard.SetTarget(drift, target);
            Storyboard.SetTargetProperty(drift, property);
            return drift;
        }
        _aurora = new Storyboard { Children = { Drift(AuroraA, "X", 140, 7), Drift(AuroraB, "X", -120, 9), Drift(AuroraB, "Y", 50, 6) } };
        _aurora.Begin();
    }

    // ---- window state --------------------------------------------------------

    void SetBusy(bool busy)
    {
        _busy = busy;
        StartButton.Visibility = busy ? Visibility.Collapsed : Visibility.Visible;
        CancelButton.Visibility = busy ? Visibility.Visible : Visibility.Collapsed;
        LinksBox.IsReadOnly = busy;
        DestinationBox.IsReadOnly = busy;
        PasteButton.IsEnabled = BrowseButton.IsEnabled = SettingsButton.IsEnabled = !busy;
        MicrosoftButton.IsEnabled = GoogleButton.IsEnabled = !busy;
        if (busy)
        {
            _scanned = 0;
            _timer.Start();
            CancelButton.Focus(FocusState.Programmatic);
        }
        else
        {
            _timer.Stop();
            Title = "CloudLink";
            _cts?.Dispose();
            _cts = null;
            StartButton.Focus(FocusState.Programmatic);
        }
    }

    /// <summary>Closing while busy asks first; Yes stops the run (unfinished files stay as .part), No keeps the window.</summary>
    void OnClosing(AppWindow sender, AppWindowClosingEventArgs args)
    {
        if (!_busy) return;
        // A second close request while the question is still open (it runs its own message loop) waits for its answer.
        if (Native.AskingNow || !Ask(_downloading ? L.T("Main_Ask_CloseWhileDownloading") : L.T("Main_Ask_CloseWhileWorking")))
        {
            args.Cancel = true;
            return;
        }
        _cts?.Cancel();
    }

    bool Ask(string question) => Native.Ask(_hwnd, question);

    void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (Theme.Motion)
        {
            var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
            var fade = new DoubleAnimation { From = 0, To = 1, Duration = TimeSpan.FromMilliseconds(450), EasingFunction = ease };
            Storyboard.SetTarget(fade, Body);
            Storyboard.SetTargetProperty(fade, "Opacity");
            var rise = new DoubleAnimation { From = 14, To = 0, Duration = TimeSpan.FromMilliseconds(550), EasingFunction = ease };
            Storyboard.SetTarget(rise, BodyShift);
            Storyboard.SetTargetProperty(rise, "Y");
            new Storyboard { Children = { fade, rise } }.Begin();
        }
        LinksBox.Focus(FocusState.Programmatic);
        if (App.Demo) ShowDemo();
    }

    // Development aid: "CloudLink.exe --demo" shows the window with sample rows; tools\screenshots.ps1 uses it.
    // Further flags: --done, --empty (with --link to keep the link), --google, --google-private (with
    // --signed-in or --waiting), --help, --settings, --light, --dark, --software (accepted, no effect in WinUI),
    // and --say <stage> <headline> <detail> for any status text (to see how a long one fits).
    void ShowDemo()
    {
        var sample = new RemoteEntry { Id = "x", Name = "x" };
        FileItem Row(string path, long size, long received, FileState state, string message = "")
        {
            var item = new FileItem { Provider = _services.OneDrive, Entry = sample, LocalPath = path, DisplayPath = path, Size = size, Received = received };
            item.Set(state, message);
            return item;
        }
        // Sizes written the way the language writes numbers, whatever this PC's regional format: the pictures
        // of each language's documentation then match its text.
        static string Amount(double value, string unit) => value.ToString("0.##", L.Culture) + " " + unit;
        LinksBox.Text = "https://1drv.ms/f/c/0123456789abcdef/Example";
        DestinationBox.Text = @"C:\Users\you\Downloads";
        VersionText.Text = L.F("Main_Version", AppInfo.Version);
        // Never the real accounts: these pictures end up in the documentation.
        MicrosoftText.Text = "you@example.com";
        MicrosoftDot.Kind = "ok";
        GoogleText.Text = L.T("Main_Account_GoogleSetUp");
        GoogleDot.Kind = "idle";
        // Fixed names for the screenshot tool, whatever this PC's real sign-in state is.
        AutomationProperties.SetName(MicrosoftButton, L.T("Main_Demo_MicrosoftAccount"));
        AutomationProperties.SetName(GoogleButton, L.T("Main_Demo_GoogleAccount"));
        // Sample folders and files, named in the language the pictures are taken in.
        string holiday = L.T("Main_Demo_Holiday");
        _items =
        [
            Row(Path.Combine(holiday, "2024", "IMG_0001.jpg"), 4_200_000, 4_200_000, FileState.Done),
            Row(Path.Combine(holiday, "2024", "IMG_0002.jpg"), 3_900_000, 3_900_000, FileState.Done, L.T("Main_Demo_AlreadyDownloaded")),
            Row(Path.Combine(holiday, "2024", L.T("Main_Demo_Video")), 1_800_000_000, 640_000_000, FileState.Downloading),
            Row(Path.Combine(holiday, L.T("Main_Demo_Notes")), 48_000, 0, FileState.Retrying, L.F("Main_Demo_NetworkRetry", 4)),
            Row(Path.Combine(holiday, L.T("Main_Demo_Plan")), 22_000, 0, FileState.Waiting),
            Row(Path.Combine(holiday, L.T("Main_Demo_Form")), 0, 0, FileState.Skipped, L.T("Main_Demo_FormSkipped")),
        ];
        Show(_items);
        CountText.Text = L.P("Main_FileCount", 6);
        StatsPanel.Visibility = Visibility.Visible;
        ShowCounts(2, 3, 1);
        Say(Stage.Running, L.F("Main_Status_Downloading", Amount(648, "MB"), Amount(1.69, "GB")),
            L.F("Main_Status_SpeedTimeLeft", Amount(11.4, "MB/s"), Format.Duration(TimeSpan.FromSeconds(92))));
        PercentText.Text = "36%";
        SetProgress(36, animate: false);

        string[] args = Environment.GetCommandLineArgs();
        bool google = args.Contains("--google");
        if (google)
        {
            // The Google Drive walkthrough: a public folder fetched with an API key.
            FileItem File(string path, long size) => Row(path, size, size, FileState.Done);
            LinksBox.Text = "https://drive.google.com/drive/folders/1AbCdEfGhIjKlMnOpQrStUvWxYz012345";
            MicrosoftText.Text = L.T("Main_Account_MicrosoftSignIn");
            MicrosoftDot.Kind = "idle";
            GoogleText.Text = L.T("Main_Account_GooglePublicOnly");
            GoogleDot.Kind = "warn";
            string trip = L.T("Main_Demo_Trip"), day1 = L.F("Main_Demo_Day", 1), day2 = L.F("Main_Demo_Day", 2);
            _items =
            [
                File(Path.Combine(trip, day1, "IMG_2041.jpg"), 5_100_000),
                File(Path.Combine(trip, day1, "IMG_2042.jpg"), 4_700_000),
                File(Path.Combine(trip, day2, L.T("Main_Demo_Clip")), 212_000_000),
                File(Path.Combine(trip, L.T("Main_Demo_Itinerary")), 31_000),
            ];
            Show(_items);
            CountText.Text = L.P("Main_FileCount", 4);
            ShowCounts(4, 0, 0);
            SetProgress(100, animate: false);
            Say(Stage.Success, L.P("Main_Outcome_Done", 4), L.F("Main_Outcome_DoneDetail", Amount(212, "MB")));
        }
        bool privateLink = args.Contains("--google-private");
        if (privateLink)
        {
            // The Google sign-in walkthrough: a private folder, opened after signing in.
            FileItem File(string path, long size) => Row(path, size, size, FileState.Done);
            LinksBox.Text = "https://drive.google.com/drive/folders/1ZyXwVuTsRqPoNmLkJiHgFeDcBa987654";
            MicrosoftText.Text = L.T("Main_Account_MicrosoftSignIn");
            MicrosoftDot.Kind = "idle";
            bool signedIn = args.Contains("--signed-in");
            GoogleText.Text = signedIn ? "you@example.com" : L.T("Main_Account_GoogleSetUp");
            GoogleDot.Kind = signedIn ? "ok" : "idle";
            string project = L.T("Main_Demo_ProjectFiles"), drawings = Path.Combine(project, L.T("Main_Demo_Drawings"));
            _items =
            [
                File(Path.Combine(project, L.T("Main_Demo_Contract")), 1_400_000),
                File(Path.Combine(drawings, L.T("Main_Demo_FloorPlan")), 8_300_000),
                File(Path.Combine(drawings, L.T("Main_Demo_SitePhoto")), 3_600_000),
                File(Path.Combine(project, L.T("Main_Demo_MeetingNotes")), 42_000),
            ];
            Show(_items);
            CountText.Text = L.P("Main_FileCount", 4);
            ShowCounts(4, 0, 0);
            SetProgress(100, animate: false);
            Say(Stage.Success, L.P("Main_Outcome_Done", 4), L.F("Main_Outcome_DoneDetail", Amount(12.7, "MB")));
        }
        if (args.Contains("--done"))
        {
            foreach (var item in _items) { item.Received = item.Size ?? 0; item.Set(FileState.Done); item.Publish(); }
            ShowCounts(6, 0, 0);
            SetProgress(100, animate: false);
            Say(Stage.Success, L.P("Main_Outcome_Done", 6), L.F("Main_Demo_DoneDetail", Amount(1.69, "GB")));
        }
        if (args.Contains("--empty"))
        {
            // The link stays only for the picture of the step that pastes it.
            if (!args.Contains("--link")) LinksBox.Text = "";
            Show(null);
            StatsPanel.Visibility = Visibility.Collapsed;
            CountText.Text = L.T("Main_Files_Caption");
            SetProgress(0, animate: false);
            Say(Stage.Idle, L.T("Main_Status_Ready"), L.T("Main_Status_PasteHint"));
        }
        // Beside the window, not modal: the screenshot tool takes them as they open.
        if (args.Contains("--help")) _ = new HelpWindow().ShowAsync(this, modal: false);
        bool waiting = args.Contains("--waiting");
        if (waiting) Say(Stage.Looking, L.T("Main_Status_WaitingGoogle"), L.T("Main_Status_WaitingGoogleDetail"));
        // A run in progress looks the way the real window does: Stop in place of Download, the rest locked.
        bool running = !google && !privateLink && !args.Contains("--done") && !args.Contains("--empty");
        if (waiting || running)
        {
            StartButton.Visibility = Visibility.Collapsed;
            CancelButton.Visibility = Visibility.Visible;
            LinksBox.IsReadOnly = DestinationBox.IsReadOnly = true;
            PasteButton.IsEnabled = BrowseButton.IsEnabled = SettingsButton.IsEnabled = false;
            MicrosoftButton.IsEnabled = GoogleButton.IsEnabled = false;
        }
        if (args.Contains("--settings"))
        {
            // Made-up values of the right shape; the boxes for the key and the secret show dots anyway.
            var shown = new Settings
            {
                GoogleApiKey = google ? "placeholder-not-a-real-key-000000000" : "",
                GoogleClientId = privateLink ? "123456789012-abcdefghijklmnopqrstuvwxyz012345.apps.googleusercontent.com" : "",
                GoogleClientSecret = privateLink ? "placeholder-not-a-real-secret-0000" : "",
            };
            // Opened from the Google button with no client saved, Settings explains why it opened.
            string? notice = privateLink ? L.T("Main_Settings_GoogleSignInReason") : null;
            _ = new SettingsWindow(shown, notice).ShowAsync(this, modal: false);
        }
        int say = Array.IndexOf(args, "--say");
        if (say >= 0 && say + 3 < args.Length && Enum.TryParse<Stage>(args[say + 1], true, out var stage))
            Say(stage, args[say + 2], args[say + 3]);
    }
}
