Polski: [CloudLink po polsku](README.pl.md)

<p align="center">
  <img src="src/CloudLink/Assets/CloudLink.png" width="96" alt="CloudLink logo">
</p>
<h1 align="center">CloudLink</h1>
<p align="center">
  Download shared OneDrive and Google Drive folders to your PC.<br>
  Paste the link, press <b>Download</b>, and get every file, checked and complete.
</p>

<p align="center">
  <img src="docs/images/downloading-dark.png" width="760" alt="CloudLink downloading a shared folder">
</p>

## Why

Browsers are a poor way to fetch a large shared folder. OneDrive and Google Drive zip it first, the zip
fails or times out on big folders, and one dropped connection means starting over. CloudLink downloads the
files themselves, one by one, resumes whatever was interrupted, and verifies each file before calling it done.

## Features

| | |
|---|---|
| **Paste and go** | Paste one or more share links (or drop them on the window). A link on the clipboard is picked up automatically. |
| **Whole folders** | A shared folder is recreated on disk with all its subfolders. Single-file links work too. |
| **Resume** | Interrupted files continue from where they stopped, after a dropped connection, **Stop**, a restart of the program or a reboot. |
| **Verified** | Each file is checked against the size and checksum the service reports (SHA-256 or QuickXorHash on OneDrive, MD5 on Google Drive). A mismatch is downloaded again. |
| **Self-healing** | Network errors, stalls, throttling and server errors are retried with growing pauses. If the network disappears, CloudLink waits for it. Failed files get a second round at the end. |
| **Clear** | One progress bar for the whole job with speed and time left, a status for every file, and a filter that shows only what needs attention. |
| **Private links** | Links shared with the signed-in account can be downloaded, not only public ones (see [Limits](#limits)). |
| **Google documents** | Docs, Sheets and Slides are exported to `.docx`, `.xlsx` and `.pptx`. |
| **Light and dark** | Follows the Windows theme. Animations follow the Windows animation setting. |
| **English and Polish** | CloudLink speaks English and Polish, following the Windows display language. You can choose the language in **Settings**, under **Language**. |

## Getting started

1. Install **AMG CloudLink** from the [Microsoft Store](https://apps.microsoft.com/detail/9NWN67GFKTF3). The Store signs it and keeps it
   up to date. Or download `CloudLink.exe` from the [latest release](../../releases/latest), or
   [build it](#building): a single file, nothing to install; see [Verifying a download](docs/SIGNING.md) for its
   signature and checksum. The first time a version starts, the exe unpacks itself to `%TEMP%\.net\CloudLink`
   (about 150 MB), which takes about 5 seconds; later starts take about a second.
2. Run it and paste a share link.
3. Choose the folder to save to and press **Download**.

The first OneDrive download opens your browser for a Microsoft sign-in with the account you already have;
there is nothing to set up in Azure. Google Drive needs a one-time setup, which the
[user guide](docs/USER-GUIDE.md#google-drive) walks through step by step, with pictures. The same guide is
published at <https://amgcloud.io/apps/cloudlink/guide/>.

<p align="center">
  <img src="docs/images/done-dark.png" width="48%" alt="A finished download">
  <img src="docs/images/empty-light.png" width="48%" alt="CloudLink in the light theme">
</p>

## Supported links

| Service | Link forms |
|---|---|
| OneDrive (personal) | `1drv.ms/...`, `onedrive.live.com/...` |
| OneDrive for work or school, SharePoint | `*.sharepoint.com/...` |
| Google Drive | `drive.google.com/drive/folders/...`, `drive.google.com/file/d/...`, `open?id=`, `uc?id=` |
| Google Docs, Sheets, Slides | `docs.google.com/document/d/...` and the like |

## How it works

CloudLink uses the services' official APIs: the Microsoft Graph *shares* API and the Google Drive v3 API.
It signs in through your browser with OAuth (authorization code with PKCE), so it never sees a password.
It reads no web pages for file lists or download addresses.

The one exception to the sign-in is a work or school link (`...sharepoint.com`) shared with *anyone with the
link*. CloudLink opens such a link the way a private browser window does, as a guest with no account, and
then uses the OneDrive API on the organisation's own SharePoint address with that guest visit. Every work
or school link is tried this way first, and one that does not open as a guest goes through the sign-in.
Microsoft does not document this way in, so a change on its side could close it; a link that SharePoint
then refuses to a guest goes through the sign-in like any other.

Each file is written as `name.part`, continued with HTTP range requests after any interruption, verified,
and only then renamed. A fresh download address is requested on every attempt, so nothing expires mid-run.
More detail is in [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md).

## Documentation

- [User guide](docs/USER-GUIDE.md): downloading, accounts, the Google Drive setup step by step, troubleshooting
  (also at <https://amgcloud.io/apps/cloudlink/guide/>)
- [Verifying and signing](docs/SIGNING.md): the signature, checksums, and signing your own build
- [Microsoft Store](docs/STORE.md): building the Store package, the listing, and the submission step by step
- [Microsoft app registration](docs/APP-REGISTRATION.md): what users need (nothing), and what a fork needs
- [Architecture](docs/ARCHITECTURE.md): how the code is organised and why
- [Brand](docs/BRAND.md): logo, colours and interface principles
- [Security](SECURITY.md): what is stored, what is sent where, how to report a problem
- [Privacy statement](docs/PRIVACY.md) and [terms of use](docs/TERMS.md)
- [Changelog](CHANGELOG.md)

## Building

Requires Windows and the .NET 10 SDK. The `dotnet` command line is enough; Visual Studio is not needed.

The first build downloads the Windows App SDK's NuGet packages, about 124 MB, which take about 500 MB once
unpacked. NuGet keeps them in `%USERPROFILE%\.nuget\packages`, or in the folder named by the `NUGET_PACKAGES`
environment variable if it is set, for example on another drive when C: is short of space.

```powershell
.\build.ps1
```

This runs the tests and writes a single self-contained `publish\CloudLink.exe` (about 65 MB, with .NET and the
Windows App SDK inside), signed with your code-signing certificate (`-CertThumbprint` to name one), and beside
it a `SHA256SUMS.txt` and a `THIRD-PARTY-NOTICES.txt` (the licences of the Microsoft components, taken from the
packages the build used). Without a certificate the build stops before building anything: use
`.\build.ps1 -CreateSelfSignedCert` for a first self-signed build, or `-NoSign` for an unsigned one. See
[docs/SIGNING.md](docs/SIGNING.md).

The tests drive the real download engine and both providers against a local server that cuts connections,
stalls, throttles and corrupts data. `dotnet test -c Release` runs them on their own. To try a change without
packing the single file, `dotnet build src\CloudLink -c Release` builds the program into
`src\CloudLink\bin\Release\net10.0-windows10.0.19041.0\win-x64\`; start `CloudLink.exe` there, under its own
name ([why](docs/ARCHITECTURE.md#the-exe-and-the-store-package)).

```powershell
.\build-msix.ps1
```

builds the package for the Microsoft Store instead (`publish-store\CloudLink_<version>.0_x64.msix`, unsigned:
the Store signs it). It needs `makeappx.exe` and `makepri.exe` from the Windows SDK, or else the copies in the
`Microsoft.Windows.SDK.BuildTools` NuGet package that the build downloads, the package identity from Partner
Center in `store\identity.json`, and a committed working tree; `-DryRun` tries the build with a made-up
identity. See [docs/STORE.md](docs/STORE.md).

## Licence

[MIT](LICENSE). Copyright (c) 2026 AMG Cloud Engineering.

The MIT licence covers CloudLink's own code. `CloudLink.exe` and the Microsoft Store package also contain
software from Microsoft, such as .NET and the Windows App SDK, each under its own licence: see
[THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).

## Limits

- Windows 11, 64-bit.
- Google Forms, Sites and My Maps have no file content and are listed as skipped.
- A Google document larger than 10 MB can only be exported when signed in (an API key is not enough).
- Google Drive requires credentials that you create yourself; Google does not allow access without them.
- Work and school Microsoft accounts usually need an administrator to approve CloudLink once for the
  organisation; that is Microsoft's default for apps from a publisher it has not verified
  ([details](docs/APP-REGISTRATION.md#work-and-school-accounts)). Personal accounts do not. A work or school
  link shared with anyone with the link needs no account at all.
- A work or school link that does not open without an account opens, through the sign-in, only for accounts
  its organisation allows, which a personal Microsoft account usually is not. Microsoft Graph then answers
  with a redirect instead of the files, and CloudLink explains what that means.
- What has been tested: OneDrive sign-in and download with a personal Microsoft account; a work or school
  folder link shared with anyone, from a person's OneDrive, downloaded without an account (a single-file
  link of the same kind worked with an earlier build of this version and is covered by automated tests
  since); and Google Drive links that anyone can open, with an API key. Not tested: work and school
  Microsoft accounts; a link to a SharePoint team site; a personal account on a personal link
  shared only with certain people; and Google sign-in for private links, which so far is covered only by
  automated tests against a local stand-in server.
