# Changelog

All notable changes are recorded here. The format follows [Keep a Changelog](https://keepachangelog.com),
and versions follow [Semantic Versioning](https://semver.org).

## [Unreleased]

Version 1.6.0 in the making: CloudLink's windows move from WPF to WinUI 3 (Windows App SDK 2.7.2), and
CloudLink now needs Windows 11. Nothing here is released yet.

### Changed
- The main window, Help and Settings are now WinUI 3 windows. Texts, sizes, switches, the single running copy
  (which still finds and wakes an older CloudLink or the Store one), the questions, the keyboard keys and the
  documentation pictures' demo states are as before. Help and Settings are still windows of their own, modal
  over the main window. As before, the focus ring shows after a click as well as after a key, Download, Save
  and Got it show the hand pointer, and the overall progress bar glides to each new value.
- CloudLink now needs Windows 11, 64-bit; 1.5.1 and earlier said Windows 10 or 11. The Microsoft Store package
  asks for Windows 11, so the Store offers this version only there. A Windows 10 PC that has CloudLink from
  the Store keeps the version it has.
- Small differences that come with WinUI: scroll bars show when the pointer is over them; the glow round the
  main button is drawn a little differently; `--software` (drawing without the graphics card, which only WPF
  had) is accepted but has no effect; `--light` and `--dark` no longer override a high-contrast theme.
- The buttons that are turned off while a download runs (Paste, Browse, Settings and the account buttons) now
  show their tooltips when the pointer rests on them; 1.5.1 showed none.
- The columns of the file list can still be dragged wider, narrower and to another place, but no column gets
  narrower than its heading, and the edge you drag stops at the edge of the list (1.5.1 let a column shrink to
  nothing or grow without limit). The columns right of it can still be pushed out of view, as in 1.5.1. A
  double click on the edge of a column fits it to its heading and the rows on screen, as before; on the file
  name's edge it now gives the file name back the room that is left, instead of fitting it to the longest name.
- Screen readers still read the file list as a table, cell by cell with each column's heading, and each row as
  its path and its status. Every cell now has a name of its own (1.5.1 named only the size), and the progress
  cell is read as its percentage.
- WinUI's own texts, such as the menu of a text box, follow the language CloudLink speaks.
- Text follows the Windows text size (Settings, Accessibility, Text size), which 1.5.1 ignored. With larger
  text, the Size and Progress columns of the file list widen to fit (a width you dragged a column to is kept,
  as long as its heading fits), and the link box grows to keep room for two lines, so its hint can wrap
  instead of being cut off; at the usual size nothing moves.
- `CloudLink.exe` from `build.ps1` is still one file that needs nothing installed, now 65 MB instead of 59 MB.
  The first time a version starts, it unpacks itself to `%TEMP%\.net\CloudLink` (about 150 MB, once for each
  version), which makes that start take about 5 seconds; later starts take about 1 second. A few seconds after
  it starts, it removes the folders that other versions left there, those of 1.x included, except one that is
  in use or was written in the last ten minutes. It removes only folders that hold a CloudLink build's files,
  and when `DOTNET_BUNDLE_EXTRACT_BASE_DIR` makes .NET unpack it somewhere else, it removes nothing. A copy
  renamed by a browser, such as `CloudLink (1).exe`, starts normally. The user guide says where the folder is
  and how to remove it.
- The Store package carries .NET and the Windows App SDK runtime inside it, as it carried .NET before, so
  Windows installs nothing else for it. It holds the windows and WinUI's texts in its resource index, and
  `build-msix.ps1` checks that the index holds every window and WinUI's Polish texts before it packs anything.
  When the `NUGET_PACKAGES` environment variable is set, the script looks there for the Windows SDK tools. The
  Store justification for `runFullTrust` names WinUI 3.
- In demo mode CloudLink no longer takes a link from the clipboard, so a real link cannot end up in a
  documentation picture.
- Building from source: the first build downloads the Windows App SDK's NuGet packages (about 124 MB, about
  500 MB once unpacked). The `dotnet` command line is still all it takes.
- `tools\screenshots.ps1` takes the pictures from the WinUI build, cut to the window's visible frame (1452 by
  1163 pixels at 150 % instead of 1470 by 1172), and no longer passes `--software`.
- Everything that is not window code (the download engine, the cloud services, sign-in, settings, the log and
  the texts in both languages) moved into a library of its own, `src/CloudLink.Core`, which uses no UI
  framework. The tests now build against it alone.
- The rows of the file list are now updated only by the window's 250 ms timer, for every row that changed
  since the last tick; the download threads no longer send change notifications of their own, which WinUI
  does not allow.
- The README, the terms of use, the privacy statement, the security notes and the Store listing say that the
  MIT licence covers CloudLink's own code, that the Microsoft components come under their own terms, and that
  the Windows App SDK can send diagnostic data to Microsoft. CloudLink's own code still has no telemetry. The
  privacy statement also says where the exe unpacks itself.

### Added
- `THIRD-PARTY-NOTICES.md` lists the Microsoft components inside `CloudLink.exe` and the Store package (.NET,
  the Windows App SDK, the WebView2 SDK and the Windows SDK projection for .NET), with their versions and
  licences. `build.ps1` and `build-msix.ps1` write `THIRD-PARTY-NOTICES.txt` with their full licence and notice
  texts, taken unchanged from the NuGet packages the build used; it is attached to each GitHub release and
  included in the Store package. A build stops if a file comes from a package whose licence is not known, or
  if `THIRD-PARTY-NOTICES.md` names another version.

### Fixed
- Asking CloudLink to close again while its question *CloudLink is still working. Stop and close?* is open no
  longer opens a second question on top of the first.
- A width you give the file name's column by dragging its edge is kept when the window changes size; 1.5.1 set
  the column's width again at every change.

## [1.5.1] - 2026-12-17

### Changed
- When CloudLink speaks Polish, the **Instrukcja krok po kroku** button in Settings and the **Prywatność**
  button in Help open the Polish pages on amgcloud.io (`/pl/apps/cloudlink/`); in English they open the
  English pages there, as in 1.5.0.
- The Polish texts of the program, its documents and its Microsoft Store listing were reworded to read as
  natural Polish rather than as a translation. The English texts are unchanged.

## [1.5.0] - 2026-12-17

### Added
- Polish for the whole app: the window, the messages, Help, Settings and the page the browser shows after a
  sign-in. CloudLink follows the Windows display language, Polish on a Polish Windows and English otherwise.
  A **Language** choice in Settings (**Same as Windows**, **English**, **Polski**) overrides that; it takes
  effect the next time CloudLink starts.
- The user guide, privacy statement, security notes, terms of use and README in Polish (`docs/pl/`,
  `README.pl.md`).
- The Microsoft Store package declares Polish, and the Store listing texts are in `store/listing/pl/`.

### Changed
- The screenshot tool (`tools/screenshots.ps1`) takes `-Language` and finds controls by name in the XAML, so
  the pictures can be made in either language.
- Sizes and other numbers in the window are written the way its language writes them (1.69 GB in English,
  1,69 GB in Polish).
- The pictures in the user guide show version 1.5.0 (they still showed 1.2.0).
- The privacy statement lists the language choice among the settings CloudLink keeps.
- The guide and privacy links in the window open the pages on amgcloud.io in every version and language
  (the GitHub exe used to open the guide on GitHub).

## [1.4.0] - 2026-11-10

### Added
- A link from an organisation's OneDrive or SharePoint (`...sharepoint.com`) that is shared with anyone with
  the link now downloads without any account, as it does in a private browser window: a folder with
  everything in it, or a single file. CloudLink opens the link as a guest and lists and downloads through
  the OneDrive API on the organisation's own SharePoint address, with resume and checksum checks as before.
  Only if the link does not open that way does it ask for the Microsoft sign-in, and it says why. A link
  that has been removed or has expired is reported as such, with no sign-in asked for.
  `docs/ARCHITECTURE.md` describes how, and why it can stop working if Microsoft changes it.

### Changed
- Every work or school link is tried without a sign-in first, also when an account is signed in. On that
  visit CloudLink goes only to SharePoint hosts and keeps the guest cookie in memory. `SECURITY.md` and
  `docs/PRIVACY.md` say what the visit sends and where.

### Fixed
- Such links used to fail with *The service reported an error: Permanent Redirect (HTTP 308)*, which is what
  Microsoft Graph answers when the signed-in account cannot open a work or school link (typically a
  personal account). That answer is now explained in words, and a redirect in general is no longer called
  an error report.
- A stored sign-in that can no longer be renewed is reported under *Sign-in did not work* also when that
  shows while the link is being looked through, not only at the sign-in check.
- An error answer whose message is not plain text, as some of SharePoint's are, is read as well.
- A failed request to the Microsoft Graph, OneDrive or Google Drive API is logged with the identifiers
  their support asks for (`request-id`, `client-request-id`, `x-ms-ags-diagnostic`, `SPRequestGuid`) and,
  for a redirect, the host and path it pointed to, without any key or share link.

## [1.3.0] - 2026-10-16

The first version in the Microsoft Store, where CloudLink is listed as AMG CloudLink.

### Added
- A Microsoft Store package. `build-msix.ps1` builds an MSIX from the same source: an ordinary
  self-contained folder instead of the single-file exe, the icons and tiles Windows asks for, and a manifest
  whose identity comes from `store\identity.json`. The Store signs the package. `docs/STORE.md` has the steps;
  the listing texts and the notes for certification are in `store\listing`.
- When CloudLink runs from an installed package it names its real data folder
  (`%LOCALAPPDATA%\Packages\<package family name>\LocalCache\Local\CloudLink`) instead of relying on the private
  view Windows gives a packaged app of `%LOCALAPPDATA%\CloudLink`. **Help → Open log** therefore works there,
  Help shows the folder that is really used and can open it, and the Store version leaves the folder of a
  `CloudLink.exe` on the same PC alone. It also says ", Microsoft Store" after its version, opens the guide on amgcloud.io,
  refuses to save downloads under AppData (File Explorer would not show them), ignores `--demo`, and lets a
  Store update wait until it is closed.
- A **Privacy** button in Help opens the privacy statement.

### Fixed
- `build.ps1` writes `SHA256SUMS.txt` with a Unix line ending, so `sha256sum -c` accepts it. (The file
  attached to the 1.2.0 release was corrected by hand.)
- A relative **Save to** folder is no longer resolved against the folder CloudLink happened to be started
  from; it asks for a full path.

### Changed
- The privacy statement covers the Microsoft Store version (where it keeps its data, what Microsoft reports
  to the publisher) and mentions the look at the clipboard for a share link. The security notes and the user
  guide say where each version keeps its files.
- The demo mode, which draws the documentation pictures, uses `you@example.com` as the sample address. The
  text CloudLink finds on the clipboard is no longer kept in memory while it runs, only a hash of it.
- Documentation: the README points to the latest release and says what has and has not been tested; the
  signing guide explains the `Status` values and mentions Smart App Control; the user guide covers an error
  on Microsoft's sign-in page and the wording of the Google button.
- The user guide has the Google Drive setup step by step, with pictures, for both routes: an API key
  restricted to the Google Drive API (public links) and sign-in through your own "Desktop app" client
  (private links). It follows Google's current console (Google Auth platform) and is also published at
  <https://amgcloud.io/apps/cloudlink/guide/>.
- When a Google Drive link is not found while only an API key is in use, CloudLink says that the link may be
  private and that signing in with the Google button is needed.
- `tools/screenshots.ps1` can mark and number controls in a picture and waits until the window has been
  drawn; the demo mode has Google Drive scenarios for the guide's pictures. The pictures of a running
  download now show **Stop** in place of **Download**, as the window does.
- The user guide has a section on checking the downloaded exe, and its troubleshooting table covers the
  Google sign-in, Google's rate limit and Smart App Control.

## [1.2.0] - 2026-10-05

### Changed
- OneDrive sign-in goes through CloudLink's Microsoft Entra app registration. The application ID is set in one
  place, `Directory.Build.props`, and compiled in; a fork or a single build can use another
  (`build.ps1 -MicrosoftClientId`).
- A stored sign-in is tied to the application ID it was made with. Changing the ID in Settings ends the
  sign-in made through the old one and deletes it.
- A build without an application ID says so: the account button reads **Microsoft: set up** and Settings
  explains what to enter, with a link to the registration guide.
- The application ID field in Settings rejects anything that is not an ID.
- `build.ps1` also uses a certificate issued to AMG Cloud Engineering, prefers one from a certificate
  authority over a self-signed one, skips a certificate whose private key cannot be opened, checks for the
  certificate before building, and stops if no application ID is configured. If signing fails, the exe is
  renamed `CloudLink.UNSIGNED.exe`.
- Published by AMG Cloud Engineering under the MIT licence.

### Added
- `docs/APP-REGISTRATION.md`: what the app registration is, who needs one, and how to create one.
- `tools/check-registration.ps1`: checks a registration without signing in.
- A sign-in refused because an organisation requires administrator approval is explained in plain words.
- At the start of a download the stored sign-in is tested; if it no longer works, the sign-in page opens
  straight away instead of the files failing one by one.
- Privacy statement and terms of use (`docs/PRIVACY.md`, `docs/TERMS.md`).
- Logo files for the app registration in `branding/`.

## [1.1.0] - 2026-10-03

### Added
- Logo, application icon and a brand theme for light and dark mode.
- Redesigned window: link and destination with one primary action, a status card with overall progress,
  speed, time left and counts, and a file list with **All / In progress / Problems**.
- In-app Help (<kbd>F1</kbd>) explaining links, sign-in, resuming, verification and problems.
- Version shown in the window, Help, Settings and the file properties.
- Drop a link anywhere on the window.
- Downloads wait for the network to come back instead of using up their attempts.
- Files that failed for a temporary reason get a second round at the end of a run.
- Completed files are tagged as downloaded from the internet (`Zone.Identifier`).
- Only one copy of CloudLink runs at a time; starting it again brings the running window forward.
- `build.ps1` signs the exe and writes `SHA256SUMS.txt`.

### Changed
- **Download** becomes **Stop** while running, then **Continue** or **Try again** as appropriate.
- The Google API key and client secret are stored encrypted for the Windows user.
- Only `https` links are accepted.

### Security
- Access tokens are never sent to a listing or export address on a host other than the service's own.

## [1.0.0] - 2026-10-03

### Added
- Download shared OneDrive and Google Drive folders and files through the official APIs.
- Resume with `.part` files, size and checksum verification, retries with backoff.
- Browser sign-in with OAuth and PKCE; sign-ins stored encrypted for the Windows user.
- Windows-safe file names; export of Google Docs, Sheets and Slides.
