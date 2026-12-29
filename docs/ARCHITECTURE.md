# Architecture

CloudLink is a .NET 10 desktop application whose windows are built with WinUI 3, from the Windows App SDK
2.7.2. The app takes it from one NuGet package, `Microsoft.WindowsAppSDK.WinUI`, which brings the SDK's Base,
Foundation and InteractiveExperiences packages and `Microsoft.Web.WebView2` with it (CloudLink shows no web
content; WebView2's three DLLs simply come along). .NET and the Windows App SDK runtime are bundled into
`CloudLink.exe` and into the Store package, so nothing has to be installed first. The only other package the
program runs with is Microsoft's `System.Security.Cryptography.ProtectedData`, which `CloudLink.Core` uses for
DPAPI. `Microsoft.Windows.SDK.BuildTools`, which WinUI also brings, and `Microsoft.Windows.SDK.BuildTools.MSIX`
are used when building only.

Not all of that is under CloudLink's MIT licence. .NET and `System.Security.Cryptography.ProtectedData` are
under the MIT licence and the WebView2 SDK under a BSD licence. The Windows App SDK and the Windows SDK
projection for .NET (`Microsoft.Windows.SDK.NET.dll` and `WinRT.Runtime.dll`, which come with the Windows
target framework) are under Microsoft's own licence terms, which allow their files to be shipped inside an app,
a self-contained one included. [THIRD-PARTY-NOTICES.md](../THIRD-PARTY-NOTICES.md) lists each of them with its
version and licence.

```
src/CloudLink.Core         everything but the windows, with no UI framework (CloudLink.Core.dll)
├── Core/
│   ├── Models.cs          RemoteEntry, FileItem, ICloudProvider, ITokenSource
│   ├── DownloadEngine.cs  folder walk, parallel download, resume, verification, retry
│   ├── OAuth.cs           browser sign-in (authorization code + PKCE), token refresh, loopback receiver
│   ├── Errors.cs          error classification, backoff, JSON GET with retry
│   ├── Hashing.cs         QuickXorHash, streaming MD5 / SHA-1 / SHA-256
│   ├── PathSafety.cs      Windows-safe, unique file names
│   ├── AppPackage.cs      what differs when installed as a package (the Microsoft Store version)
│   ├── Loc.cs             the texts in English or Polish, and the amgcloud.io addresses
│   ├── WindowsTheme.cs    the light or dark app mode chosen in Windows
│   ├── ListUpdate.cs      the changes that bring a shown list up to date, row by row
│   ├── TableColumns.cs    the file list's columns: their order, widths and the rules for dragging them
│   ├── FillGlide.cs       when the overall bar's fill glides to a new value, and when it follows the bar at once
│   ├── UnpackedCopies.cs  removes the folders older builds of the exe unpacked to %TEMP%
│   └── Settings.cs        settings, the data folder, version info, log
├── Providers/
│   ├── OneDriveProvider.cs     Microsoft Graph shares API, and the guest route below
│   ├── SharePointGuest.cs      the guest visit for work or school links shared with anyone
│   └── GoogleDriveProvider.cs  Google Drive v3 API
├── Resources/             Main, Dialogs, Core and Providers texts (.resx English, .pl.resx Polish)
└── Services.cs            the HTTP clients, sign-ins and providers, wired together once
src/CloudLink              the program and its WinUI 3 windows (CloudLink.exe)
├── Program.cs             entry point: language, the single running copy, then the windows
├── App.xaml(.cs)          brand colours for dark, light and high contrast, control styles, unexpected faults
├── Theme.cs               light or dark as Windows has it, motion preference
├── MainWindow.xaml(.cs)   the window
├── FileTable.cs           the file list: columns that can be dragged, rows laid out from them
├── FileTablePeers.cs      the file list as a table for screen readers
├── FileRows.xaml(.cs)     the file list's template, its row and the styles of its header
├── HelpWindow.xaml(.cs)   in-app help
├── SettingsWindow.xaml(.cs)
├── Logo.xaml(.cs)         the mark, drawn from shapes
├── BrandProgressBar.cs, GlowButton.cs, StatusDot.cs   the overall bar, the main button, the status dots
├── TipArea.cs             the tooltip of a turned-off button
├── LocExtension.cs        {l:Loc Key=...}: a text in CloudLink's language, for XAML
├── Guard.cs               logs and shows a fault in an event handler instead of ending the program
├── WindowPlacement.cs     sizes, centring, Help and Settings as owned windows
├── Native.cs, Taskbar.cs  message boxes, taskbar progress and the other Windows functions WinUI lacks
└── app.manifest           per-monitor DPI, long paths
tests/CloudLink.Tests      engine, provider, sign-in, text, list, column, progress bar and clean-up tests (against CloudLink.Core, with a scripted local HTTP server)
tools/                     icon, Store asset, screenshot and notices generators, app-registration check
store/                     manifest, identity and listing texts of the Microsoft Store package (built by build-msix.ps1)
branding/                  logo files for use outside the program
```

## Providers

A provider turns a share link into `RemoteEntry` objects and hands out download requests. The engine knows
nothing about OneDrive or Google Drive.

```csharp
interface ICloudProvider
{
    bool Matches(Uri link);
    Task<RemoteEntry> ResolveAsync(Uri link, CancellationToken ct);
    Task<IReadOnlyList<RemoteEntry>> ListAsync(RemoteEntry folder, CancellationToken ct);
    Task<HttpRequestMessage> CreateDownloadRequestAsync(RemoteEntry file, CancellationToken ct);
    void OnUnauthorized();
}
```

**OneDrive.** The link is encoded as Graph's `u!<base64url>` share token and resolved with
`GET /shares/{token}/driveItem` and `Prefer: redeemSharingLink`. Children are listed through
`/drives/{driveId}/items/{id}/children`, falling back to `/shares/{token}/items/{id}/children` if the
drive refuses direct addressing. Content comes from `.../content`, which redirects to a short-lived
storage address; the access token is not forwarded to it.

**SharePoint links shared with anyone.** A work or school link (`*.sharepoint.com`, or the same under `.cn`
or `.us`) is first opened the way a private browser window opens it, whether or not an account is signed
in. CloudLink follows the link with a cookie store of its own and takes each redirect itself, only over
HTTPS and only to another SharePoint host; an address anywhere else, such as the Microsoft sign-in page
that a link for certain people leads to, is not requested. SharePoint redirects to its folder page and
leaves a guest session cookie (`FedAuth`). With that cookie the OneDrive API v2.0 on the same host
(`https://{host}/_api/v2.0`, the same JSON as Graph) serves the guest:
`/shares/{token}/driveItem` for the shared item, `.../driveItem/children` for its contents, and
`/drives/{driveId}/items/{id}/children` below it (`/shares/{token}/items/{id}` is closed to a guest). A
next page of a listing is followed only on that host. A file's content comes from its
`@content.downloadUrl`, asked for afresh on every attempt: a pre-authorised address that needs no cookie
and honours `Range`, so the download engine fetches it like any other, without the guest cookie. A file
that is itself the shared item is asked for through its drive first and through the share if the drive
refuses. The guest's requests carry a User-Agent that begins like a Windows browser's
(`Mozilla/5.0 (Windows NT 10.0; Win64; x64) CloudLink/x.y.z`); SharePoint refuses the API to a guest
otherwise. The cookie lives in memory only, in a store that belongs to that one link, and is never written
to disk.

When the guest session runs out the API answers 401 `unauthenticated`, and the visit is made again with an
empty cookie store, once for all the requests that wait on it. If that new visit does not end where the
first one did or leaves no guest session, or SharePoint goes on refusing the renewed guest, the visit is
closed for the rest of the run: the files still to come fail at once, each with the reason, instead of each
making a visit of its own.
A file for which SharePoint gives no download address (a link that allows viewing only) fails once, without
further attempts.

What happens when a link does not open as a guest depends on the answer. If the link leads away from
SharePoint, if SharePoint refuses the visit, or if the API refuses the guest with 401, 403 or 404 or sends
it elsewhere, the link goes the Graph way above, and only then does the window ask for the sign-in, saying
why. A link SharePoint does not know is reported, and nothing asks for a sign-in. SharePoint shows that in
one of two ways: it answers the link with 404, or, for a link that has been removed or has expired, with a
page of its own (status 200, no guest cookie) while the API says the sharing link cannot be found (404; a
link that exists but needs an account gets 401 there). Any other answer, such as a 400 or a page where the item should be, is reported as it stands when
nobody is signed in; with an account signed in, the link is handed to Graph instead. A passing failure (a
timeout, 429, 5xx) is tried again a few times and then reported either way. Microsoft does not document
guest access to this API; it was worked out from what a browser does, and the fallback is what keeps a
refusal on Microsoft's side from leaving such links unopened. For an answer that is not a refusal, the
window tells a user who is not signed in that signing in first sends the link the Graph way. Only links from a person's OneDrive
(`{tenant}-my.sharepoint.com`) have been tried; for a link to a team site the API address on the host's
root may not be the right one, and the link would then go the Graph way.

When Graph answers a work or school link with a redirect (308, often with no `Location`), the signed-in
account cannot open it; typically it is a personal account, which an organisation's link rarely admits. By
then the link has been tried as a guest too, and the message says both. A failed request to the Graph,
Drive or guest API, other than a 401 or a 429, is logged with whichever of the `request-id`,
`client-request-id`, `x-ms-ags-diagnostic`, `SPRequestGuid` and `x-msedge-ref` headers it carries and the
host and path of any `Location`, with a share's encoded link (`u!...`) left out. Of the guest visit itself
the log has hosts and status codes only, and of a failed download the file's name and the error text.

**A change Microsoft has announced.** According to Message Center post MC1492958 (October 2026), from
1 April 2027 Microsoft's file APIs stop returning download addresses that carry their own key, and stop
redirecting to them. Both routes download from such addresses today: Graph's `.../content` redirects to
one, and the guest route asks for `@content.downloadUrl`. Both have to be tried against the new behaviour
before that date.

**Google Drive.** The file ID (and resource key, for older links) is parsed from the link. Listing uses
`files.list` with paging; content uses `files.get?alt=media`. Google-native documents are exported.
Shortcuts are followed. Requests carry the signed-in account's token, or an API key if there is no sign-in.

## The download of one file

1. If the destination file exists with the listed size, or with the modified time CloudLink stamps on
   completion, it is done.
2. Otherwise bytes are appended to `name.part`. If a part file exists, the request carries
   `Range: bytes=<length>-`. A `206` at the wrong offset, or a `416`, discards the part and starts over.
   A `200` means the server ignored the range, and the file is rewritten from the start.
3. A watchdog cancels the request if no data arrives for 60 seconds.
4. The finished length is compared with the length the server stated.
5. The file is hashed and compared with the listing. On a mismatch the part is deleted and the file is
   downloaded again. If two complete downloads agree with each other but not with the listing, the listing
   is taken to be stale (SharePoint lists out-of-date checksums for some Office files) and the file is kept
   with a note.
6. The part is tagged with the internet zone, renamed to its real name, and stamped with the remote
   modified time.

Failures are classified as transient (network, timeout, 401, 408, 429, 5xx, throttling 403) or permanent
(404, access denied, disk full). Transient failures are retried with exponential backoff, honouring
`Retry-After`. The failure count resets whenever data arrives, so a slow, flaky connection keeps making
progress; a file is abandoned only after 8 failures in a row with nothing received. While the PC has no
network the loop waits instead of counting failures. When all files have been tried, those that failed for
a transient reason get one more round.

## Sign-in

`OAuthSession` implements the authorization-code flow with PKCE for both services. It opens the system
browser and receives the redirect on a random loopback port, bound to `127.0.0.1` and `::1` only, checking
the `state` value. The refresh token is stored together with the application ID it was issued to, encrypted
with DPAPI for the current Windows user; a sign-in is used only with the application it belongs to.
Access tokens live in memory and are refreshed shortly before they expire or when a request returns `401`.

## User interface

The windows are WinUI 3 windows. `Program.Main` settles the language before any window exists: CloudLink's
own texts follow .NET's culture, and WinUI's own texts, such as the menu of a text box, follow the process's
preferred language, which is set to match. The Store version also sets the package's language override,
because Windows sets a packaged process's language again from the package's language list while WinUI
starts. It then takes the mutex `Local\CloudLink.SingleInstance`. A second copy sets the event
`Local\CloudLink.Wake` instead and exits, and the running copy comes forward. Every CloudLink since 1.2 uses
these two names, so the exe and the Store version also find each other. Only then does WinUI start.

Help and Settings are top-level windows of their own, owned by the main window and modal over it
(`WindowPlacement.ShowOwnedAsync`). Questions and error messages are Windows message boxes owned by the
window, one at a time. WinUI ends the program when an exception leaves an `async void` handler or a queued
callback, so each of those runs inside `Guard`, which logs the fault, shows its message and lets the program
carry on.

The file list is a `FileTable`, a `ListView` with a header row in its template (`FileRows.xaml`). The header
and every row lay themselves out from one `TableColumns` object in `CloudLink.Core`, which holds the order of
the columns, their widths and the rules for them: the file name takes the room the others leave at their usual
widths until someone drags its own edge (so a dragged edge stays under the pointer and the columns right of it
move, as in 1.5.1), no column gets narrower than its heading, and a width someone chose is kept when the window
or the text size changes. Dragging a heading or an edge changes that object, and the header and the rows on screen
follow at once. Nothing of it is saved. Its automation peers (`FileTablePeers.cs`) show screen readers a table,
as WPF's GridView did: a data grid with the Grid and Table patterns, a header of header items that a screen
reader can resize, and cells with their row, column and heading, so Narrator can move cell by cell. WinUI 2.7.2
does not pass a table's own list of headings on to screen readers (fixed upstream after 2.7.2); the heading of
each cell does come through. **In progress** and **Problems** show a second list, which `ListUpdate` keeps up
to date in place: only the rows that leave are removed and only the rows that join are inserted, so the rows
that stay keep their selection and keyboard focus. When the Windows text size is raised, the Size and Progress
columns widen to fit their widest text, and the link box grows to keep two lines.

`FileItem` is the only object shared between worker threads and the window. Workers update its fields and
count each change, and never raise change notifications themselves. A 250 ms timer on the UI thread calls
`FileItem.Publish`, which raises one notification for each row that changed since the last tick, and
recomputes the totals. Notifications therefore come only from the UI thread, which WinUI requires. The
list is virtualised, so the cost depends on the rows that change, not the number of files.

Animations (the overall bar gliding to each new value, its shimmer, the drifting light behind the header) run
only while work is in progress, and not at all when Windows animations are off or over a remote session. All
three move on WinUI's composition thread, so the window's own thread does no drawing work for them; while the
bar glides, a composition sprite draws its fill. The fill glides only to a new value (`FillGlide`); when the bar
itself gets wider or narrower, the fill follows at once, as in 1.5.1. WinUI opens no tooltip over a turned-off
control, so the buttons a download turns off sit in a `TipArea`, a panel of the button's size that shows the
button's tooltip meanwhile.

## The exe and the Store package

`build.ps1` publishes one self-contained file. The Windows App SDK expects its files on disk beside the
program, so the exe is built with `IncludeAllContentForSelfExtract`: on its first start it unpacks everything,
about 150 MB, to `%TEMP%\.net\CloudLink\<build id>` and runs from there. That start takes about 5 seconds;
later starts of the same build use the folder again and take about 1 second. The bundled resource index is
named `resources.pri`, the name WinUI looks for whatever the exe is called, so a copy that a browser renamed
`CloudLink (1).exe` still finds its windows; the build stops if the index is named otherwise.

Nothing in .NET removes those folders, so the first running copy does it, a few seconds after it starts
(`UnpackedCopies`). It removes only folders under `%TEMP%\.net` that are named like a build, hold a CloudLink
build's files (also those of 1.x), are not its own, were not written in the last ten minutes and are not in
use. When `DOTNET_BUNDLE_EXTRACT_BASE_DIR` makes .NET unpack somewhere else, it removes nothing.

`build-msix.ps1` packs the ordinary folder publish instead, with .NET and the Windows App SDK in it, so the
package depends on no framework package and nothing is unpacked to `%TEMP%`. Its `resources.pri` holds the
pictures and, merged in, the compiled windows and WinUI's texts; see [STORE.md](STORE.md#3-build-the-package).

WinUI brings its own texts in 86 languages. All of them stay in CloudLink's resource index. Of the `.mui`
files beside WinUI's DLLs the project keeps English and Polish only, and a publish stops if any other
language is left in or one of en-us, en-GB and pl-PL is missing.

Both scripts write `THIRD-PARTY-NOTICES.txt` with `tools\make-notices.ps1`. It matches every file of a folder
publish to the NuGet package it came from, by name, size and SHA-256, and copies the licence and notice files
of each package that supplied one, unchanged. A file that is not CloudLink's own and comes from no package, a
package without a licence the script knows, or a version that `THIRD-PARTY-NOTICES.md` does not name stops the
build. `build.ps1` makes that folder publish for this check only and leaves the file beside the exe, for the
release page; `build-msix.ps1` checks its own layout and puts the file in the package.

A folder build (`dotnet build src\CloudLink -c Release`) writes `CloudLink.exe` to
`src\CloudLink\bin\Release\net10.0-windows10.0.19041.0\win-x64\`. Start it there, beside its files and under
its own name: in a folder build the resource index is `CloudLink.pri`, named after the exe, and a renamed copy
cannot find its windows' resources.

## Application ID

Microsoft identifies the app by the application (client) ID of an Entra app registration. CloudLink's is
set by the `CloudLinkMicrosoftClientId` property in `Directory.Build.props`, compiled in as assembly
metadata, and read by `Settings.BuiltInMicrosoftClientId`. An ID entered in Settings takes precedence.
See [APP-REGISTRATION.md](APP-REGISTRATION.md).

## Versioning

The version lives in `Directory.Build.props` and follows [Semantic Versioning](https://semver.org). It is
compiled into the exe (file properties, window header, Help, `User-Agent`). When built from a git checkout,
the commit hash is appended, for example `1.2.0 (a1b2c3d)`.
