<#
.SYNOPSIS
    Writes THIRD-PARTY-NOTICES.txt for a build of CloudLink: the licence and notice files of every NuGet package
    that supplied a file of the program, copied unchanged out of the packages this very build used.

    Every file of the program is matched to the package it came from, by name, size and SHA-256. The build stops
    when a file is not one of CloudLink's own and comes from no package, when a package that ships has no licence
    the script knows, and when THIRD-PARTY-NOTICES.md does not name the version built: the licence of everything
    that ships must be accounted for. build.ps1 and build-msix.ps1 run it; see docs\ARCHITECTURE.md.

.PARAMETER Publish
    A folder holding exactly the files that ship: a folder publish of src\CloudLink.

.PARAMETER Assets
    src\CloudLink\obj\project.assets.json, which the restore of the same build wrote. It names the NuGet folder
    the restore used (the one in the NUGET_PACKAGES environment variable when that is set), the packages, and
    the runtime packs with their exact versions.

.PARAMETER Rid
    win-x64 or win-arm64: the runtime the folder was published for.

.PARAMETER Out
    The file to write, UTF-8 with CRLF line endings. The licence texts in it are the packages' files, byte for byte.

.PARAMETER Heading
    Its first line, for example "CloudLink 1.6.0 (a1b2c3d)".

.PARAMETER Table
    The THIRD-PARTY-NOTICES.md whose table must name each package that ships, with the version built. By default
    the one at the root of the repository.
#>
[CmdletBinding(PositionalBinding = $false)]   # a mistyped parameter stops the script instead of being ignored
param(
    [Parameter(Mandatory = $true)][string]$Publish,
    [Parameter(Mandatory = $true)][string]$Assets,
    [Parameter(Mandatory = $true)][ValidateSet('win-x64', 'win-arm64')][string]$Rid,
    [Parameter(Mandatory = $true)][string]$Out,
    [Parameter(Mandatory = $true)][string]$Heading,
    [string]$Table = (Join-Path $PSScriptRoot '..\THIRD-PARTY-NOTICES.md')
)
$ErrorActionPreference = 'Stop'
# .NET resolves a relative path against another folder than PowerShell does.
$Publish = (Resolve-Path -LiteralPath $Publish).Path.TrimEnd('\')
$Assets = (Resolve-Path -LiteralPath $Assets).Path
$Table = (Resolve-Path -LiteralPath $Table).Path
$Out = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Out)
$tableName = Split-Path $Table -Leaf

$hashes = @{}
function Get-Sha256([string]$path) {
    if (-not $hashes.ContainsKey($path)) { $hashes[$path] = (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash.ToLowerInvariant() }
    $hashes[$path]
}

# --- 1. The candidates: every package of the restore, and the runtime packs it downloaded for this runtime -----
$restore = Get-Content -LiteralPath $Assets -Raw -Encoding UTF8 | ConvertFrom-Json
$folders = @($restore.packageFolders.PSObject.Properties | ForEach-Object { $_.Name })
if (-not $folders) { throw "$Assets names no NuGet package folder." }

$packages = New-Object System.Collections.Generic.List[object]
function Add-Package([string]$id, [string]$version, [string]$path) {
    if ($packages | Where-Object { $_.Id -eq $id -and $_.Version -eq $version }) { return }
    # The first folder that holds the package is the one NuGet takes it from, as it does with fallback folders.
    $folder = $folders | ForEach-Object { Join-Path $_ $path } | Where-Object { Test-Path -LiteralPath $_ -PathType Container } |
        Select-Object -First 1
    if (-not $folder) { throw "The package $id $version is not in $($folders -join ', '). Restore the project first." }
    $packages.Add([pscustomobject]@{
        Id = $id; Version = $version; Folder = (Resolve-Path -LiteralPath $folder).Path
        Files = 0; Taken = New-Object System.Collections.Generic.List[string]
    })
}
foreach ($library in $restore.libraries.PSObject.Properties) {
    if ($library.Value.type -ne 'package') { continue }
    $id, $version = $library.Name.Split('/')
    Add-Package $id $version $library.Value.path
}
foreach ($framework in $restore.project.frameworks.PSObject.Properties) {
    foreach ($download in @($framework.Value.downloadDependencies)) {
        if (-not $download) { continue }
        # A runtime pack for another processor supplies nothing to this build.
        $packRid = [regex]::Match($download.name, '\.(win-(x86|x64|arm64))$')
        if ($packRid.Success -and $packRid.Groups[1].Value -ne $Rid) { continue }
        $exact = [regex]::Match($download.version, '^\[\s*([^,\s]+)\s*,\s*([^\]\s]+)\s*\]$')
        if (-not $exact.Success -or $exact.Groups[1].Value -ne $exact.Groups[2].Value) {
            throw "$Assets gives $($download.name) no exact version: $($download.version)"
        }
        $version = $exact.Groups[1].Value
        Add-Package $download.name $version "$($download.name)/$version".ToLowerInvariant()
    }
}

# --- 2. Every file of the program, matched to the packages holding a file of the same name, size and SHA-256 --
$byNameAndSize = @{}   # case-insensitive, as Windows file names are
foreach ($package in $packages) {
    foreach ($file in Get-ChildItem -LiteralPath $package.Folder -Recurse -File -Force) {
        $key = "$($file.Name)|$($file.Length)"
        if (-not $byNameAndSize.ContainsKey($key)) { $byNameAndSize[$key] = New-Object System.Collections.Generic.List[object] }
        $byNameAndSize[$key].Add([pscustomobject]@{ Package = $package; Path = $file.FullName })
    }
}

# --- 3. A file that matches no package must be one of CloudLink's own: the app host with CloudLink's name and icon
#        written in (so it matches nothing), the program, its resource index, its icon and its Polish texts. The
#        single-file exe also carries the project's manifest, its XAML sources and its picture (build.ps1).
$ownFile = '^(CloudLink\.(exe|dll|Core\.dll|deps\.json|runtimeconfig\.json|pri)|resources\.pri|Assets\\CloudLink\.(ico|png)|' +
    'app\.manifest|(App|FileRows|HelpWindow|Logo|MainWindow|SettingsWindow)\.xaml|' +
    '[a-z]{2,3}(-[a-z0-9]+)*\\CloudLink(\.[a-z0-9]+)*\.resources\.dll)$'
$programFiles = @(Get-ChildItem -LiteralPath $Publish -Recurse -File -Force)
if (-not $programFiles) { throw "$Publish holds no files." }
$ownFiles = 0; $unknown = @()
foreach ($file in $programFiles) {
    $relative = $file.FullName.Substring($Publish.Length + 1)
    $from = @{}
    $holders = $byNameAndSize["$($file.Name)|$($file.Length)"]
    if ($holders) {
        $hash = Get-Sha256 $file.FullName
        foreach ($holder in $holders) {
            if ((Get-Sha256 $holder.Path) -eq $hash) { $from["$($holder.Package.Id)/$($holder.Package.Version)"] = $holder.Package }
        }
    }
    # A file that several packages hold, byte for byte, counts for each of them: any of their licences may apply.
    foreach ($package in $from.Values) { $package.Files++ }
    if ($from.Count -gt 0) { continue }
    if ($relative -match $ownFile) { $ownFiles++ } else { $unknown += $relative }
}
if ($unknown) {
    throw "These files of the program come from no package this build restored, so their licence is unknown: $($unknown -join ', '). Find where they come from, then add the package to THIRD-PARTY-NOTICES.md or, for a file of CloudLink's own, its name to tools\make-notices.ps1."
}

# --- 4. The packages that ship are those that supplied a file; build-only packages supply none.
$shipped = @($packages | Where-Object { $_.Files -gt 0 } | Sort-Object Id)

# --- 5. Their licence and notice files, from each package's top folder, and the fixed rule for the two packages
#        that have no licence file of their own.
$texts = New-Object System.Collections.Generic.List[object]
function Get-Name($package) { "$($package.Id) $($package.Version)" }
function Add-Text($package, [string]$path, $source, [string]$why) {
    $hash = Get-Sha256 $path
    $text = $texts | Where-Object { $_.Hash -eq $hash } | Select-Object -First 1
    if (-not $text) {
        $text = [pscustomobject]@{ Hash = $hash; Path = $path; Name = (Split-Path $path -Leaf); Source = (Get-Name $source)
                                   Why = $why; For = New-Object System.Collections.Generic.List[string] }
        $texts.Add($text)
    }
    if (-not $text.For.Contains((Get-Name $package))) { $text.For.Add((Get-Name $package)) }
    $package.Taken.Add($(if ((Get-Name $source) -eq (Get-Name $package)) { $text.Name } else { "$($text.Name) of $(Get-Name $source) ($why)" }))
}
function Read-Nuspec($package) {
    $nuspec = @(Get-ChildItem -LiteralPath $package.Folder -Filter *.nuspec -File)
    if ($nuspec.Count -ne 1) { throw "$($package.Id) $($package.Version) should have one .nuspec in $($package.Folder)." }
    $document = New-Object Xml.XmlDocument
    $document.Load($nuspec[0].FullName)
    $document.SelectSingleNode("/*[local-name()='package']/*[local-name()='metadata']")
}
function Get-Package([string]$id) {
    $found = @($packages | Where-Object Id -eq $id)
    if ($found.Count -ne 1) { throw "The licence rule needs exactly one $id package in this restore, but it has $($found.Count)." }
    $found[0]
}
$noLicence = @()
foreach ($package in $shipped) {
    $inPackage = @(Get-ChildItem -LiteralPath $package.Folder -File -Force |
        Where-Object { 'license.txt', 'notice.txt', 'third-party-notices.txt' -contains $_.Name } | Sort-Object Name)
    foreach ($file in $inPackage) { Add-Text $package $file.FullName $package '' }
    $hasLicence = [bool]($inPackage | Where-Object Name -eq 'license.txt')
    $hasRule = $true
    switch ($package.Id) {
        'Microsoft.Windows.SDK.NET.Ref' {
            # The licence its .nuspec names is the Windows SDK's, the document with this ID, which the MSIX build
            # tools carry word for word as sdk_license.txt.
            $url = (Read-Nuspec $package).SelectSingleNode("*[local-name()='licenseUrl']").InnerText
            if ($url -ne 'https://aka.ms/WinSDKLicenseURL') {
                throw "The .nuspec of $($package.Id) $($package.Version) names the licence '$url', not https://aka.ms/WinSDKLicenseURL. Read the licence it names and change the rule in tools\make-notices.ps1."
            }
            $tools = Get-Package 'Microsoft.Windows.SDK.BuildTools.MSIX'
            $sdkLicence = Join-Path $tools.Folder 'sdk_license.txt'
            if (-not (Test-Path -LiteralPath $sdkLicence)) { throw "$($tools.Id) $($tools.Version) has no sdk_license.txt, the text of the Windows SDK licence." }
            $eulaId = 'EULAID:WIN10SDK.RTM.AUG_2018_en-US'
            if (@([IO.File]::ReadAllLines($sdkLicence) | ForEach-Object { $_.Trim() }) -cnotcontains $eulaId) {
                throw "sdk_license.txt of $($tools.Id) $($tools.Version) lacks the line $eulaId, so it is not the licence that https://aka.ms/WinSDKLicenseURL leads to. Compare the two and change the rule in tools\make-notices.ps1."
            }
            Add-Text $package $sdkLicence $tools 'the licence at https://aka.ms/WinSDKLicenseURL'
        }
        'System.Security.Cryptography.ProtectedData' {
            # Part of .NET, under the MIT licence, built in the same repository as .NET's runtime pack, whose
            # LICENSE.TXT is that licence.
            $metadata = Read-Nuspec $package
            $licence = $metadata.SelectSingleNode("*[local-name()='license']")
            $repository = $metadata.SelectSingleNode("*[local-name()='repository']")
            if (-not $licence -or $licence.GetAttribute('type') -ne 'expression' -or $licence.InnerText -ne 'MIT') {
                throw "The .nuspec of $($package.Id) $($package.Version) does not give the licence expression MIT. Check its licence and change the rule in tools\make-notices.ps1."
            }
            if (-not $repository -or $repository.GetAttribute('url') -ne 'https://github.com/dotnet/dotnet') {
                throw "The .nuspec of $($package.Id) $($package.Version) does not name the repository https://github.com/dotnet/dotnet. Check its licence and change the rule in tools\make-notices.ps1."
            }
            $runtime = Get-Package "Microsoft.NETCore.App.Runtime.$Rid"
            $runtimeRepository = (Read-Nuspec $runtime).SelectSingleNode("*[local-name()='repository']")
            if (-not $runtimeRepository -or $runtimeRepository.GetAttribute('url') -ne $repository.GetAttribute('url')) {
                throw "The .nuspec of $($runtime.Id) $($runtime.Version) does not name the repository $($repository.GetAttribute('url')), so its LICENSE.TXT is not known to be the licence of $($package.Id)."
            }
            $mit = @(Get-ChildItem -LiteralPath $runtime.Folder -File -Force | Where-Object Name -eq 'license.txt')
            if ($mit.Count -ne 1) { throw "$($runtime.Id) $($runtime.Version) has no LICENSE.TXT." }
            Add-Text $package $mit[0].FullName $runtime 'the MIT licence of .NET'
        }
        default { $hasRule = $false }
    }
    if (-not $hasLicence -and -not $hasRule) { $noLicence += "$($package.Id) $($package.Version)" }
}
if ($noLicence) {
    throw "These packages supply files of the program but have no licence file and no rule in tools\make-notices.ps1: $($noLicence -join ', '). Find their licence and add a rule."
}

# --- 6. THIRD-PARTY-NOTICES.md must name every package that ships with the version built (a runtime pack by its
#        name without the runtime).
$withoutRid = { param($name) $name -replace '\.win-(x86|x64|arm64)$', '' }
$rows = @(); $header = $null
foreach ($line in [IO.File]::ReadAllLines($Table)) {
    if ($line -notmatch '^\s*\|') { if ($header) { break } else { continue } }
    $cells = @($line.Trim().Trim('|').Split('|') | ForEach-Object { $_.Trim().Trim('`') })
    if (-not $header) { $header = $cells; continue }
    if ($cells[0] -match '^:?-+:?$') { continue }
    $rows += [pscustomobject]@{
        Version  = $cells[[array]::IndexOf($header, 'Version')]
        Packages = @([regex]::Matches($cells[[array]::IndexOf($header, 'NuGet package')], '[A-Za-z][A-Za-z0-9]*(\.[A-Za-z0-9-]+)+') |
            ForEach-Object { & $withoutRid $_.Value })
    }
}
if (-not $header -or [array]::IndexOf($header, 'Version') -lt 0 -or [array]::IndexOf($header, 'NuGet package') -lt 0) {
    throw "$Table has no table with the columns Version and NuGet package."
}
$unlisted = @()
foreach ($package in $shipped) {
    $name = & $withoutRid $package.Id
    $listed = @($rows | Where-Object { $_.Packages -contains $name })
    if (-not $listed) { $unlisted += "$tableName does not list $name" }
    elseif (-not ($listed | Where-Object Version -eq $package.Version)) {
        $unlisted += "$tableName lists $name $($listed[0].Version), this build used $($package.Version)"
    }
}
if ($unlisted) { throw "$($unlisted -join '; '). Bring its table up to date with the packages the build used." }

# --- 7. The file: heading, the list of components, then each text unchanged under a ruled heading. A text that
#        several packages hold, byte for byte, is written once under all their names.
$utf8 = New-Object Text.UTF8Encoding $false
$stream = New-Object IO.MemoryStream
function Write-Line([string]$line = '') {
    $bytes = $utf8.GetBytes($line + "`r`n")
    $stream.Write($bytes, 0, $bytes.Length)
}
$rule = '=' * 80
Write-Line $Heading
Write-Line
Write-Line 'This file was written by tools\make-notices.ps1 from the NuGet packages this build used. Do not edit it.'
Write-Line
Write-Line 'COMPONENTS: the packages the program''s files come from, the licence and notice files taken from them, and'
Write-Line "how many of the program's $($programFiles.Count) files come from each ($ownFiles are CloudLink's own)."
Write-Line
foreach ($package in $shipped) {
    Write-Line (Get-Name $package)
    Write-Line "    Licence and notice files: $($package.Taken -join ', ')"
    Write-Line "    Files of the program: $($package.Files)"
}
foreach ($text in $texts) {
    Write-Line
    Write-Line $rule
    Write-Line "$($text.Name) of $($text.Source)$(if ($text.Why) { ", $($text.Why)" })"
    Write-Line "For: $($text.For -join ', ')"
    Write-Line "SHA-256: $($text.Hash)"
    Write-Line $rule
    Write-Line
    $bytes = [IO.File]::ReadAllBytes($text.Path)
    $stream.Write($bytes, 0, $bytes.Length)
    if ($bytes.Length -gt 0 -and $bytes[$bytes.Length - 1] -ne 10) { Write-Line }   # the text ends without a line break
}
$parent = Split-Path $Out
if ($parent -and -not (Test-Path -LiteralPath $parent)) { New-Item -ItemType Directory -Force $parent | Out-Null }
[IO.File]::WriteAllBytes($Out, $stream.ToArray())

[pscustomobject]@{
    File       = $Out
    Components = $shipped.Count
    Texts      = $texts.Count
    KB         = [math]::Round($stream.Length / 1KB)
}
