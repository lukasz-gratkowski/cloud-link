# Third-party notices

CloudLink's own code is under the [MIT License](LICENSE). `CloudLink.exe` and the Microsoft Store package also
contain the Microsoft software below. It is not CloudLink's own: each part comes under its own licence, named
here, and CloudLink's MIT License does not cover it. Using CloudLink means using these parts under their
licences (see the [terms of use](docs/TERMS.md)).

| Component | Version | NuGet package | Licence | In CloudLink |
|---|---|---|---|---|
| Windows App SDK: WinUI 3 and the Windows App SDK runtime | 2.7.2 | Microsoft.WindowsAppSDK.WinUI, Microsoft.WindowsAppSDK.Foundation, Microsoft.WindowsAppSDK.InteractiveExperiences | Microsoft Software License Terms, Microsoft Windows App SDK | `Microsoft.ui.xaml.dll`, `Microsoft.WindowsAppRuntime.dll` and the other Microsoft files beside them |
| WebView2 SDK | 1.0.3719.77 | Microsoft.Web.WebView2 | BSD 3-Clause | `Microsoft.Web.WebView2.Core.dll`, `Microsoft.Web.WebView2.Core.Projection.dll` and `WebView2Loader.dll`, which come with WinUI; CloudLink does not use them |
| .NET runtime and libraries | 10.0.10 | Microsoft.NETCore.App.Runtime.win-x64 (win-arm64 in an arm64 build) | MIT | the .NET files, and the start-up code in `CloudLink.exe` |
| System.Security.Cryptography.ProtectedData, part of .NET | 10.0.16 | System.Security.Cryptography.ProtectedData | MIT | `System.Security.Cryptography.ProtectedData.dll` |
| Windows SDK projection for .NET | 10.0.19041.57 | Microsoft.Windows.SDK.NET.Ref | Microsoft Software License Terms, Microsoft Windows Software Development Kit (SDK) for Windows 10 | `Microsoft.Windows.SDK.NET.dll` and `WinRT.Runtime.dll` |

## Where the full texts are

`THIRD-PARTY-NOTICES.txt` holds every licence and notice file of these packages, unchanged. It is:

- attached to every release on GitHub, beside `CloudLink.exe` and `SHA256SUMS.txt`;
- inside the Microsoft Store package, beside `CloudLink.exe` in the folder Windows installs it to.

`build.ps1` and `build-msix.ps1` write it with `tools\make-notices.ps1` from the NuGet packages the build used,
so it matches the program it comes with. The build stops if a file of the program comes from a package whose
licence the script does not know, or if the table above names another version than the one built.

Each licence can also be read on its own:

- Windows App SDK: `license.txt` in each of its packages, also at
  <https://www.nuget.org/packages/Microsoft.WindowsAppSDK.WinUI/2.7.2/license>. Microsoft's notices for
  third-party material in it are in the `NOTICE.txt` of the Microsoft.WindowsAppSDK.WinUI package.
- WebView2 SDK: `LICENSE.txt` and `NOTICE.txt` in its package; the licence also at
  <https://www.nuget.org/packages/Microsoft.Web.WebView2/1.0.3719.77/license>.
- .NET: `LICENSE.TXT` and `THIRD-PARTY-NOTICES.TXT` in the runtime package (the licence also at
  <https://github.com/dotnet/runtime/blob/main/LICENSE.TXT>), and `THIRD-PARTY-NOTICES.TXT` in the
  ProtectedData package.
- Windows SDK projection: <https://aka.ms/WinSDKLicenseURL>. Its two files are on Microsoft's list of files that
  may be shipped with a program, <https://learn.microsoft.com/legal/windows-sdk/redist>, and Microsoft's notices
  for its products are at <https://aka.ms/thirdpartynotices>.
