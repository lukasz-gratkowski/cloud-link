Polski: [Bezpieczeństwo](docs/pl/SECURITY.md)

# Security

## What CloudLink does and does not do

- It only downloads from OneDrive and Google Drive. It never uploads, changes or deletes files there. Opening a
  OneDrive link records the signed-in account as having opened it, as opening it in a browser does.
- It never runs, opens or unpacks what it downloads.
- It talks only to Microsoft's and Google's sign-in and API hosts, to the SharePoint host of a work or
  school link, and to the storage addresses those hosts hand out or redirect to. CloudLink's own code has no
  telemetry and no update check. The Microsoft components it includes (the Windows App SDK) can send
  diagnostic data to Microsoft, as the [privacy statement](docs/PRIVACY.md) explains. (The Microsoft Store
  version, AMG CloudLink, is updated by the Store.)

## Sign-in and stored data

- Sign-in happens in your browser using OAuth 2.0 authorization code with PKCE. CloudLink never sees a
  password. The redirect is received on a random loopback port (`127.0.0.1` / `::1` only) and is accepted
  only with the matching `state` value.
- Refresh tokens, the Google API key and the Google client secret are stored in CloudLink's data folder,
  encrypted with Windows DPAPI for the current user. Access tokens are kept in memory only. The folder is
  `%LOCALAPPDATA%\CloudLink`; for the Microsoft Store version it is a folder of that name inside the package's
  own data folder (`%LOCALAPPDATA%\Packages\AMGCloudEngineering.AMGCloudLink_zwcny3vzz9sd6\LocalCache\Local\CloudLink`), which
  Windows removes when the app is uninstalled. **Help** shows the address and can open the folder.
- `settings.json` in the same folder also holds, unencrypted, the address of each signed-in account, the last
  folder saved to, and the application and client IDs.
- Access tokens are sent only to the API host. They are not forwarded on redirects to storage hosts, and
  listing pages or export links that point to another host are refused.
- The log (`cloudlink.log`) records file names and error messages. It does not record tokens or keys.

## Work or school links opened without an account

- A work or school link (`...sharepoint.com`) is first visited without a sign-in, the way a private browser
  window visits it, whether or not an account is signed in. To SharePoint it is an anonymous use of the link
  from your internet address.
- On that visit CloudLink takes each redirect itself and goes only to SharePoint hosts, over HTTPS. A link
  that leads anywhere else, such as the Microsoft sign-in page, is not followed there; it is opened through
  the sign-in instead.
- The guest cookie SharePoint sets is kept in memory, in a cookie store used for that link alone, and is
  never written to disk. It is not sent with downloads: files come from the download addresses SharePoint
  hands out, which carry their own short-lived key, and no access token is sent to them either.
- A listing page that points to another host is refused.
- These requests carry a User-Agent that begins like a Windows browser's and then names CloudLink and its
  version. SharePoint does not serve a guest otherwise.
- The log records the hosts and the outcome of the visit, not the link, the cookie or a download address.

## Downloaded files

- Names from the service are sanitised before use: path separators and other characters Windows forbids
  are replaced, reserved device names are prefixed, and `.` / `..` cannot be produced, so a hostile name
  cannot place a file outside the destination folder.
- Completed files are tagged with the internet zone (`Zone.Identifier`), as browsers do, so SmartScreen and
  Office Protected View still apply when a downloaded file is opened.
- Content is verified against the checksum the service lists.

## The unpacked program

- `CloudLink.exe` from GitHub unpacks itself on its first start to `%TEMP%\.net\CloudLink\<build id>` and runs
  from there. [docs/SIGNING.md](docs/SIGNING.md) says which of those files are signed. The Microsoft Store
  version unpacks nothing.
- A few seconds after it starts, it deletes the folders that other builds unpacked there. It deletes only
  folders in `%TEMP%\.net\CloudLink` (or `CloudLink (1)` and the like, for a renamed copy) that are named like a
  build and hold a CloudLink build's files, and none that is in use or was written in the last ten minutes. If
  `DOTNET_BUNDLE_EXTRACT_BASE_DIR` tells .NET to unpack somewhere else, it deletes nothing.

## Permissions requested

| Service | Scope | Why |
|---|---|---|
| Microsoft | `Files.ReadWrite.All`, `User.Read`, `offline_access` | Graph opens share links only for apps with a read-write files permission. `User.Read` shows which account is signed in. |
| Google | `drive.readonly` | Read files and folders shared with, or visible to, the signed-in account. |

The Microsoft application (client) ID built into CloudLink identifies CloudLink's app registration. It is
not a secret: desktop apps sign in without one. You can sign in through your own registration instead by
entering its ID in **Settings**; see [docs/APP-REGISTRATION.md](docs/APP-REGISTRATION.md).

## Release integrity

Releases on GitHub carry an Authenticode signature and a `SHA256SUMS.txt`. See [docs/SIGNING.md](docs/SIGNING.md).
The Microsoft Store version is a package that the Store checks and signs.

## Reporting a vulnerability

Please open a private security advisory on the repository (**Security → Report a vulnerability**) rather
than a public issue. Include the version shown in the window header and steps to reproduce.
