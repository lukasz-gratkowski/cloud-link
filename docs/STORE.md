# CloudLink in the Microsoft Store

The Store version is the same program, built as an MSIX package and listed as **AMG CloudLink**. The Store signs
the package, so Windows knows the publisher: no *Windows protected your PC*, no blocked start under Smart App
Control, and updates arrive through the Store. `CloudLink.exe` on GitHub stays as it is.

State on 16 October 2026: AMG CloudLink 1.3.0 is published in the Microsoft Store, at
<https://apps.microsoft.com/detail/9NWN67GFKTF3>. Sections 5 to 10 were written before the first submission, from
Microsoft's documentation of 7 October 2026 (Store Policies 7.19 and 7.20, App Developer Agreement 8.11).

**Contents**

1. [Account, name and first audience](#1-account-name-and-first-audience)
2. [The identity](#2-the-identity)
3. [Build the package](#3-build-the-package)
4. [Try the package](#4-try-the-package)
5. [Before you submit](#5-before-you-submit)
6. [The submission, page by page](#6-the-submission-page-by-page)
7. [Listing texts](#7-listing-texts)
8. [Pictures](#8-pictures)
9. [Notes for certification](#9-notes-for-certification)
10. [After certification](#10-after-certification)
11. [Updates](#11-updates)
12. [What is different in the Store version](#12-what-is-different-in-the-store-version)

## 1. Account, name and first audience

- **Account.** The product belongs to the company account of AMG Cloud Engineering. Store policy 10.14 asks
  for a company account when the publisher name reads as a business; an individual account cannot be converted
  into one. The package identity and the publisher name printed in every package come from the account the
  product was created in.
- **Name.** Store names are unique, and the package must carry a reserved one. The names OneDrive, SharePoint
  and Google Drive must stay out of the product name, the keywords and the logo, and no service logo or caption
  may be added to a screenshot. In the description, and in the app's own window as a screenshot shows it, they
  appear as plain text.
- **First audience.** A submission can go to a *private audience* (people you list) and be made public later.
  The other direction does not exist: once public, a product can never be made private again.

## 2. The identity

A product is created under <https://aka.ms/submitwindowsapp> → **New product** → **MSIX or PWA app** → type the
name → **Check availability** → **Reserve product name**. A reservation lapses after three months without a
submission.

**Product management** → **Product identity** then shows the values that go into
[`store/identity.json`](../store/identity.json), exactly as shown (capitals, spaces and punctuation count):

| In Partner Center | In `identity.json` | For AMG CloudLink |
|---|---|---|
| Package/Identity/Name | `IdentityName` | `AMGCloudEngineering.AMGCloudLink` |
| Package/Identity/Publisher | `Publisher` | `CN=3CB22127-D696-4E4D-82B3-C7A209F636F1` |
| Package/Properties/PublisherDisplayName | `PublisherDisplayName` | AMG Cloud Engineering |
| the reserved product name | `DisplayName` | AMG CloudLink |
| Package Family Name | (part of the data folder's name) | `AMGCloudEngineering.AMGCloudLink_zwcny3vzz9sd6` |
| Store ID | (makes the Store link) | `9NWN67GFKTF3` |

These values are printed inside every package; they are not secrets. A fork needs a product and an identity of
its own, and has to replace the family name where the documents give the data folder.

## 3. Build the package

Commit first, then:

```powershell
.\build-msix.ps1
```

It runs the tests, publishes CloudLink as an ordinary self-contained folder (with .NET and the Windows App SDK
in it, so the package depends on no framework package), draws the 72 icon and tile pictures, fills in
[`store/AppxManifest.xml`](../store/AppxManifest.xml), builds the package's resource index (`resources.pri`)
and packs `publish-store\CloudLink_<version>.0_x64.msix`. The index holds the pictures and, merged in from the
`CloudLink.pri` that the publish writes, the compiled windows and WinUI's own texts in every language. The
package is not signed; the Store signs it. The build stops if the index lacks a picture named in the manifest,
one of the windows or WinUI's Polish texts, none of which `makeappx` itself would notice.

- It needs `makeappx.exe` and `makepri.exe` from the Windows SDK (found automatically, or `-SdkBin <folder>`).
  Without the Windows SDK it uses the copies in the `Microsoft.Windows.SDK.BuildTools` NuGet package that the
  build brings (in the `NUGET_PACKAGES` folder when that environment variable is set).
- The package's version line shows the commit it was built from, so the build stops while there are
  uncommitted changes. `-Uncommitted` builds anyway, for a test on this PC; that package must not be uploaded.
- `-DryRun` builds with a made-up identity into a folder of its own. That package cannot be uploaded either.
- The version is the one in `Directory.Build.props` with `.0` added. The Store keeps the fourth part for
  itself, and every update needs a higher version.
- The manifest asks for Windows 11 (`MinVersion` 10.0.22000.0, the first Windows 11), so the Store offers the
  package only on Windows 11, as the listing says.
- The logo for the listing is written to `publish-store\listing\store-logo-300.png`.

## 4. Try the package

The Store only signs the package after certification, so a local test needs one of these:

- **Developer Mode** (Settings → System → Advanced → For developers; before Windows 11 25H2: System → For
  developers. It needs an administrator). Then, in an ordinary PowerShell, after a build without `-DryRun`:

  ```powershell
  Add-AppxPackage -Register .\publish-store\stage-x64\layout\AppxManifest.xml
  ```

  This registers the unpacked folder with the real identity, and Windows runs CloudLink from that folder.
  Remove the registration before building again:

  ```powershell
  Get-AppxPackage AMGCloudEngineering.AMGCloudLink | Remove-AppxPackage
  ```

- **A private audience in the Store** (section 10): the certified, Store-signed package, installed the way
  customers will install it. Slower, because each round is a certification of up to three working days.

Close any `CloudLink.exe` first: the two versions bring each other's window forward instead of starting a
second copy. Start AMG CloudLink from the Start menu, not from a terminal that itself belongs to a packaged
app. Then check:

| Check | Expected |
|---|---|
| Start menu entry and taskbar icon, dark and light theme | "AMG CloudLink", the cloud mark at full size, without a coloured plate behind it |
| The version line | "Version 1.6.0, Microsoft Store" |
| Microsoft sign-in, with the default browser closed beforehand | The browser opens, the page says *Signed in*, the account button shows the address |
| A download, and **Stop** then **Continue** | Files arrive, are marked Done and carry on after Stop |
| `Get-ChildItem "$env:LOCALAPPDATA\Packages\AMGCloudEngineering.AMGCloudLink_zwcny3vzz9sd6\LocalCache\Local\CloudLink"` | `settings.json` and, after a sign-in, `microsoft.token` (the log appears with the first error or with **Open log**) |
| **Help**, last card | Names that same folder; **Open that folder** opens it |
| **Help → Open log** | Notepad shows the log, without offering to create a file |
| **Language** set to **Polski** in Settings, CloudLink started again, then Help, Settings and a right-click in the link box | Both windows open, in Polish; the menu's commands are in Polish too, for example *Wklej* and *Zaznacz wszystko* (WinUI's own texts, read from the package's resource index) |
| **Save to** set to a folder under `AppData` | Refused with an explanation |
| Signed in, network unplugged, then **Download** | After about a minute: *The link could not be opened*, with a network message; no crash |
| A second start | Brings the first window forward |
| Remove the registration (or uninstall) | The `Packages\AMGCloudEngineering.AMGCloudLink_zwcny3vzz9sd6` folder is gone; `%TEMP%\.net\CloudLink` got no new folder |

Microsoft also asks for a run of the Windows App Certification Kit before submitting; it is the technical part
of certification. For the registered package, from an elevated PowerShell (not run yet for CloudLink):

```powershell
cd "<Windows Kits>\10\App Certification Kit"
.\appcert.exe reset
.\appcert.exe test -packagefullname (Get-AppxPackage AMGCloudEngineering.AMGCloudLink).PackageFullName -reportoutputpath <full path>\wack-report.xml
```

## 5. Before you submit

- Publish the current [privacy statement](PRIVACY.md), [terms of use](TERMS.md), [user guide](USER-GUIDE.md),
  [security notes](../SECURITY.md) and licence page (the MIT licence with its section on the Microsoft
  components) on amgcloud.io, then open the live pages and look for the dates of the privacy statement and the
  terms and for "Route A" in the guide. The Store links to the privacy page and the licence page, and
  certification reads them; the listing and the notes for certification send people to the guide.
- Try the two paths that have not been run yet, or take them out of the listing (section 7 says where):
  Google sign-in for private links, and a work or school Microsoft account on a SharePoint link. Microsoft's
  certification guidance asks for finished products.
- Make the test material for section 9 and keep it alive after publication; published apps are re-checked.
- In the Microsoft Entra app registration, point the terms and privacy addresses at the amgcloud.io pages, so
  the sign-in page, the Store listing and the app all show the same documents.

## 6. The submission, page by page

**App overview** → **Product release** → **Start submission**.

| Page | Field | Value |
|---|---|---|
| Pricing and availability | Markets | all (the default) |
| | Audience | **Private audience** for the first round, with your own Microsoft account in the group (create it under Engage → Customer groups → Create new group → Known user group) |
| | Base price | Free; no trial |
| Properties | Category | Utilities + tools; subcategory File managers |
| | Does this product access, collect or transmit personal information? | Yes |
| | Privacy policy URL | `https://amgcloud.io/apps/cloudlink/privacy/` (always required for a desktop program) |
| | Website | `https://amgcloud.io/apps/cloudlink/` |
| | Support contact | `https://amgcloud.io/support/` |
| | Contact details | Required for a company account |
| | Product declarations | Leave "This product has been tested to meet accessibility guidelines" unticked until it has been. Untick "Windows can include this product's data in automatic backups to OneDrive": the stored sign-ins are bound to one Windows account. |
| Age ratings | the questionnaire | See below |
| Packages | | Upload the `.msix`. If it says the name is not one of your reserved names, `DisplayName` in `identity.json` is wrong. |
| Store listings | | Sections 7 and 8 |
| Submission options | Publishing hold | For the private round keep "Publish this submission as soon as it passes certification" |
| | Notes for certification | Section 9 |
| | Restricted capabilities | [`store/listing/restricted-capability.txt`](../store/listing/restricted-capability.txt). Without it the submission cannot be approved. |

Then **App overview** → **Submit for certification**. It takes up to three working days, and the review of
`runFullTrust` can add to that.

**Age ratings.** The questionnaire's wording can only be seen in Partner Center. The true answers, by topic:
the app is a utility; no violence, sexual content, profanity, drugs, gambling or hate content; users do not
communicate or exchange content with each other through it; it does not share location or personal
information with third parties; no purchases; it is not a web browser or search engine. That should give the
lowest rating everywhere.

## 7. Listing texts

The texts are plain files in [`store/listing`](../store/listing), one line per paragraph, ready to copy. The
counts below were taken from those files.

| Field in Partner Center | File | Length | Limit |
|---|---|---|---|
| Short description | `short-description.txt` | 239 characters | 1,000; the first 270 are shown in some places |
| Description | `description.txt` | about 4,900 characters | 10,000; plain text, no web addresses |
| Product features | `features.txt` | 15 lines, the longest 107 characters | 20 features of 200 characters |
| Keywords (formerly search terms) | `keywords.txt` | 7 terms, 17 words | 7 terms of 40 characters, 21 words; no other products' names (policy 10.1.3) |
| Copyright and trademark info | `copyright.txt` | 171 characters | 200 |
| Additional system requirements, minimum | `system-requirements.txt` | 6 lines | 11 of 200 characters |

Other fields:

- **What's new in this version**: `whats-new.txt`, 437 characters of 1,500 (empty for a first submission).
- **Developed by**: AMG Cloud Engineering
- **Additional license terms**: the address `https://amgcloud.io/apps/cloudlink/license/`. That page holds the
  MIT licence and says which Microsoft components the package contains and under which terms, which the
  Windows App SDK's licence asks users to be given ([THIRD-PARTY-NOTICES.md](../THIRD-PARTY-NOTICES.md)). The
  text of [LICENSE](../LICENSE) alone would leave them out. Left empty, Microsoft's standard terms apply
  instead.

The description opens with what the app depends on (policy 10.2.4) and ends with the trademark and
no-affiliation lines.

**Polish listing.** The package declares English (en-US) and Polish (pl-PL) in its manifest, so Partner Center
offers a Polish listing next to the English one (Store listings → Polish; if it is not listed, add it under
**Manage additional languages**). Its texts are in [`store/listing/pl`](../store/listing/pl), file for file the
same as the English ones:

| Field | File | Length |
|---|---|---|
| Short description | `pl/short-description.txt` | 268 characters |
| Description | `pl/description.txt` | about 5,600 characters |
| Product features | `pl/features.txt` | 15 lines, the longest 150 characters |
| Keywords | `pl/keywords.txt` | 7 terms, 19 words, the longest 34 characters |
| Copyright and trademark info | `pl/copyright.txt` | 166 characters |
| Additional system requirements, minimum | `pl/system-requirements.txt` | 6 lines |
| What's new in this version | `pl/whats-new.txt` | 491 characters |
| Screenshot captions | `pl/screenshot-captions.txt` | one line per picture |

Website, support and privacy addresses, the licence terms and the notes for certification are not per
language; they are entered once.

Some lines describe paths that have not been run against the real services yet. Try them first (section 5).
If Google sign-in for private links has not been tried by then, change the listing to what has been:

- in the description, *Google Drive*: "an API key for links that anyone can open, or an OAuth client for
  private links" becomes "an API key, which opens links that anyone can open", and "describes both options
  step by step" becomes "describes it step by step";
- in the description, *Requirements and limitations*: remove the line about documents larger than 10 MB;
- in the system requirements: "Your own Google Cloud API key, for Google Drive links".

If a work or school account has not been tried, remove the paragraph *Work and school accounts* from the
description; links shared with anyone, which have been tried, are covered under *OneDrive and SharePoint*.

## 8. Pictures

**Screenshots.** One is required, four or more are recommended, ten is the limit; PNG, 1366 × 768 or larger.
Show only CloudLink's own window with the sample data: no pictures of Microsoft's or Google's pages, no added
logos or slogans. The window itself names OneDrive and Google Drive in plain text, as it must to be shown
truthfully. Microsoft's trademark page asks for screenshots free of its product names while the Store policy
asks for screenshots that show the product as it is; if certification objects, that is the point to answer.

Type this in a PowerShell window (`pwsh -File` does not pass the list on as a list):

```powershell
dotnet build src\CloudLink -c Release
tools\screenshots.ps1 -Out publish-store\listing\screenshots -Only downloading-dark, done-dark, empty-light, downloading-light, google-key-4-done
```

The window is 980 × 800 units, so the pictures reach the minimum only on a display set to 150 % scaling or
more (the picture of the window's visible frame is then 1452 × 1163). The tool needs a connected desktop
session, and the PowerShell window it runs in should be in front: Windows lets the windows it opens come to the
front only then, and a window left behind has a grey caption in its picture (the tool warns).

| Picture | Caption |
|---|---|
| `downloading-dark` | A shared folder on its way down: overall progress, speed, time left and a status for every file. |
| `done-dark` | Finished. Every file was checked against the size and checksum the service reports. |
| `empty-light` | Paste a share link, choose where to save, press Download. |
| `downloading-light` | A dropped connection is retried without your help. Press Stop at any time and continue later. |
| `google-key-4-done` | Google Drive folders too, after a one-time setup with credentials you create yourself. |

For the Polish listing, the same pictures with the window in Polish, and the captions from
`store/listing/pl/screenshot-captions.txt`:

```powershell
tools\screenshots.ps1 -Language pl -Out publish-store\listing\screenshots-pl -Only downloading-dark, done-dark, empty-light, downloading-light, google-key-4-done
```

**Store logo.** Upload `publish-store\listing\store-logo-300.png` as the 1:1 app tile icon (300 × 300). The box
art and poster art slots are for games.

## 9. Notes for certification

A tester cannot download the OneDrive sample, a personal OneDrive link, without signing in, and policy 10.3.1 asks for a working test
account when a product needs one. [`store/listing/notes-for-certification.txt`](../store/listing/notes-for-certification.txt)
therefore starts with a test that needs no account at all (Google Drive with a test key) and gives a test
account for the OneDrive one. Replace every `[...]`; the filled text has to stay under 2,000 characters. The
filled copy holds a key and a password: keep it out of the repository.

What the placeholders need:

- **Google sample**: a folder shared as *Anyone with the link*, with a few files of your own, and an API key
  from a separate Google Cloud project restricted to the Google Drive API, as the
  [user guide](USER-GUIDE.md#google-drive) describes. Microsoft's testers see the key; delete it if it is ever
  misused.
- **OneDrive sample**: a folder on a personal OneDrive shared as *Anyone with the link can view*, without
  expiry or password, holding five or six files of your own, 30 to 60 MB in all so that Stop and Continue can
  be tried.
- **Test account**: a personal Microsoft account made only for this, never the Partner Center account. Sign in
  to it once beforehand, so that the tester is not the first to do so.
- Use only material that is yours to share.

## 10. After certification

1. **Private test.** On **Product identity**, copy the address for products that are only visible to certain
   people. Open it on a PC whose Store app is signed in with the personal Microsoft account in the group,
   install, and go through the table in section 4.
2. **Go public.** **Start update** → Pricing and availability → Audience: **Public audience**. On Submission
   options choose "Don't publish this submission until I select Publish now", so the website can change on the
   same day. Submit. Going public cannot be reversed.
3. When it has passed, press **Publish now**, and on the same day set `status` and `storeUrl` in the website's
   `content/apps/cloudlink.json` (`https://apps.microsoft.com/detail/9NWN67GFKTF3`), mention the Store in the
   README's *Getting started*, take the "is being prepared" sentences out of the privacy statement, the
   security notes and the user guide, and check that the Store page shows the publisher you intended.
4. The badge comes from <https://apps.microsoft.com/badge>; use its markup as generated.

## 11. Updates

1. Raise `Version` in `Directory.Build.props`, add the changelog entry, and commit.
2. `.\build-msix.ps1`
3. **Product release** → **Start update** → Packages → upload the new `.msix`; in **Store listings** paste each
   language's `whats-new.txt` and any listing text that changed → **Submit for certification**.
   Windows installs Store updates by itself. CloudLink's manifest asks Windows to wait with an update until the
   app is closed, so a running download is not cut off (Windows 11 24H2 and later).

From 1.6.0 on the package asks for Windows 11; 1.5.1 and earlier asked for Windows 10 version 2004. The Store
gives each PC the highest version on the Packages page that the PC can run, so while a 1.5.1 package is still
listed there, Windows 10 PCs are offered 1.5.1. Remove it there (**Remove**, under the package's details) so
that the Store agrees with the listing. A Windows 10 PC that already has CloudLink keeps the version it has.

Uploads can be scripted later with the Microsoft Store Developer CLI
(`msstore publish <path to the .msix> -id 9NWN67GFKTF3`). It needs an Entra tenant linked to the Partner Center
account and an Entra application with the Manager role, and it cannot make the first submission.

## 12. What is different in the Store version

| | `CloudLink.exe` from GitHub | Microsoft Store |
|---|---|---|
| Name in the Start menu | none (a single file) | AMG CloudLink |
| Signed by | a self-signed certificate (Windows says *Unknown publisher*) | the Store |
| Updates | download the new exe | the Store, by itself |
| Program files | unpacked on the first start of each version to `%TEMP%\.net\CloudLink` (about 150 MB; that start takes about 5 seconds); each start removes the folders other versions left there | installed by Windows with the package, removed on uninstall |
| Settings, sign-ins, log | `%LOCALAPPDATA%\CloudLink`, kept until deleted | `%LOCALAPPDATA%\Packages\AMGCloudEngineering.AMGCloudLink_zwcny3vzz9sd6\LocalCache\Local\CloudLink`, removed on uninstall |
| Version line in the window | `Version 1.6.0 (commit)` | `Version 1.6.0, Microsoft Store`; Help and Settings add the commit |
| Saving under `AppData` | allowed | refused: Windows would keep the files where File Explorer does not show them |
| `--demo` | sample window for documentation pictures | ignored |

The two do not share settings or sign-ins: someone who moves from the exe to the Store version signs in again
and enters the Google credentials again. Only one of them runs at a time; starting the second brings the
first one's window forward.

The code that knows about the package is [`Core/AppPackage.cs`](../src/CloudLink.Core/Core/AppPackage.cs).
