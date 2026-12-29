<#
.SYNOPSIS
    Tests, publishes and signs CloudLink. Output goes to .\publish: CloudLink.exe, one file with .NET and the
    Windows App SDK inside it, SHA256SUMS.txt and THIRD-PARTY-NOTICES.txt (the licences of the Microsoft
    components, taken from the packages the build used). On its first start the exe unpacks itself to
    %TEMP%\.net\CloudLink (about 150 MB, once for each build), and removes the folders that other builds left there.

    The first build downloads the Windows App SDK's NuGet packages (about 500 MB). They go where NuGet puts them:
    the folder in the NUGET_PACKAGES environment variable when it is set, otherwise %USERPROFILE%\.nuget\packages.

.PARAMETER CertThumbprint
    Thumbprint of the code-signing certificate to use (CurrentUser\My or LocalMachine\My).
    Defaults to $env:CLOUDLINK_SIGN_THUMBPRINT, then to a valid certificate whose subject starts with
    "CN=AMG Cloud Engineering" or "CN=CloudLink" (one issued by a certificate authority before a self-signed one).

.PARAMETER CreateSelfSignedCert
    If no certificate is found, create a self-signed one for this user. A self-signed signature proves the
    file was not altered after the build, but Windows does not know the publisher: see docs\SIGNING.md.

.PARAMETER NoSign
    Skip signing.

.PARAMETER MicrosoftClientId
    Application (client) ID to build in for OneDrive sign-in, overriding the one in Directory.Build.props
    for this build only, or "none" for a build without one. See docs\APP-REGISTRATION.md.
#>
param(
    [string]$CertThumbprint = $env:CLOUDLINK_SIGN_THUMBPRINT,
    [string]$MicrosoftClientId,
    [switch]$CreateSelfSignedCert,
    [switch]$NoSign
)
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot

$idArgs = @()
if ($MicrosoftClientId) {
    if ($MicrosoftClientId -ne 'none' -and -not [guid]::TryParse($MicrosoftClientId, [ref][guid]::Empty)) {
        throw "-MicrosoftClientId must be a GUID, or 'none' for a build without one: $MicrosoftClientId"
    }
    if ($MicrosoftClientId -ne 'none') { $MicrosoftClientId = ([guid]$MicrosoftClientId).ToString() }
    $idArgs = @("-p:CloudLinkMicrosoftClientId=$MicrosoftClientId")
}

# A build is expected to carry an application ID; one without has to be asked for by name.
if (-not $MicrosoftClientId) {
    $node = ([xml](Get-Content Directory.Build.props -Raw)).SelectSingleNode('/Project/PropertyGroup/CloudLinkMicrosoftClientId')
    $configured = if ($node) { $node.InnerText.Trim() } else { '' }
    if (-not [guid]::TryParse($configured, [ref][guid]::Empty)) {
        throw "Directory.Build.props has no application ID in CloudLinkMicrosoftClientId. Set it, or pass -MicrosoftClientId <guid>, or -MicrosoftClientId none for a build without one."
    }
}

# A certificate can be listed as having a private key that Windows can no longer open (the key was stored
# for another logon, or its protection was lost). Signing with it fails, so it is tested first.
function Test-PrivateKey($certificate) {
    try {
        $key = [System.Security.Cryptography.X509Certificates.RSACertificateExtensions]::GetRSAPrivateKey($certificate)
        if (-not $key) { $key = [System.Security.Cryptography.X509Certificates.ECDsaCertificateExtensions]::GetECDsaPrivateKey($certificate) }
        return [bool]$key
    }
    catch { return $false }
}

function Find-SigningCert {
    $all = @(Get-ChildItem Cert:\CurrentUser\My -CodeSigningCert) + @(Get-ChildItem Cert:\LocalMachine\My -CodeSigningCert -ErrorAction SilentlyContinue)
    $valid = $all | Where-Object { $_.HasPrivateKey -and $_.NotAfter -gt (Get-Date) }
    if ($CertThumbprint) {
        $match = $valid | Where-Object Thumbprint -eq ($CertThumbprint -replace '\s', '') | Select-Object -First 1
        if (-not $match) { throw "No valid code-signing certificate with thumbprint $CertThumbprint." }
        if (-not (Test-PrivateKey $match)) { throw "The private key of certificate $CertThumbprint cannot be opened from this session." }
        return $match
    }
    $ours = $valid | Where-Object { $_.Subject -like 'CN=AMG Cloud Engineering*' -or $_.Subject -like 'CN=CloudLink*' }
    foreach ($dead in $ours | Where-Object { -not (Test-PrivateKey $_) }) {
        Write-Warning "Skipping certificate '$($dead.Subject)' ($($dead.Thumbprint)): its private key cannot be opened from this session."
    }
    # A certificate issued to the publisher is preferred over a self-signed one.
    $ours | Where-Object { Test-PrivateKey $_ } |
        Sort-Object @{ Expression = { $_.Subject -eq $_.Issuer } }, @{ Expression = 'NotAfter'; Descending = $true } |
        Select-Object -First 1
}

# The paths of the files a single-file exe carries, from the manifest that .NET's bundler writes into it. The
# host holds the manifest's offset in the 8 bytes before a fixed 32-byte marker. .NET 6 to .NET 10 write bundle
# format 6; another format stops the build rather than being misread.
function Get-BundledFile([string]$path) {
    $bytes = [IO.File]::ReadAllBytes($path)
    $marker = [byte[]](0x8b, 0x12, 0x02, 0xb9, 0x6a, 0x61, 0x20, 0x38, 0x72, 0x7b, 0x93, 0x02, 0x14, 0xd7, 0xa0, 0x32,
                       0x13, 0xf5, 0xb9, 0xe6, 0xef, 0xae, 0x33, 0x18, 0xee, 0x3b, 0x2d, 0xce, 0x24, 0xb3, 0x6a, 0xae)
    $at = 7
    do {
        $at = [Array]::IndexOf($bytes, $marker[0], $at + 1)
        if ($at -lt 0 -or $at -gt $bytes.Length - $marker.Length) { throw "$path is not a .NET single-file bundle." }
        $k = 1
        while ($k -lt $marker.Length -and $bytes[$at + $k] -eq $marker[$k]) { $k++ }
    } while ($k -lt $marker.Length)
    $reader = New-Object IO.BinaryReader((New-Object IO.MemoryStream(, $bytes)), ([Text.Encoding]::UTF8))
    $reader.BaseStream.Position = [BitConverter]::ToInt64($bytes, $at - 8)
    $format = $reader.ReadUInt32(); [void]$reader.ReadUInt32()
    if ($format -ne 6) { throw "$path is a single-file bundle of format $format, which Get-BundledFile in build.ps1 cannot read." }
    $count = $reader.ReadInt32()
    [void]$reader.ReadString()                                  # the bundle's ID
    foreach ($n in 1..5) { [void]$reader.ReadInt64() }          # where deps.json and runtimeconfig.json are, flags
    for ($n = 0; $n -lt $count; $n++) {
        foreach ($m in 1..3) { [void]$reader.ReadInt64() }      # offset, size, compressed size
        [void]$reader.ReadByte()                                # type
        $reader.ReadString().Replace('/', '\')
    }
}

# The certificate is settled before anything is built, so a missing one stops the build with nothing half-made.
$cert = $null
if (-not $NoSign) {
    $cert = Find-SigningCert
    if (-not $cert -and $CreateSelfSignedCert) {
        $cert = New-SelfSignedCertificate -Type CodeSigningCert -Subject 'CN=AMG Cloud Engineering (self-signed)' `
            -CertStoreLocation Cert:\CurrentUser\My -KeyAlgorithm RSA -KeyLength 3072 -HashAlgorithm SHA256 `
            -KeyExportPolicy NonExportable -NotAfter (Get-Date).AddYears(3)
        Write-Host "Created self-signed certificate $($cert.Thumbprint)"
    }
    if (-not $cert) {
        throw 'No code-signing certificate found. Pass -CertThumbprint, -CreateSelfSignedCert, or -NoSign for an unsigned build. See docs\SIGNING.md.'
    }
}

dotnet test -c Release -nologo -v q @idArgs
if ($LASTEXITCODE -ne 0) { throw 'Tests failed.' }

# The licences of what the exe carries. tools\make-notices.ps1 matches each file of a folder publish of the same
# program to the NuGet package it came from; a file whose licence is unknown stops the build here, before
# anything is in publish\. A single file also carries every Content and None item of the project, even one not
# copied to the output: the MSIX build tools set AutoIncludeCopyToPublishDirectoryItems for a single-file
# publish only, so this publish asks for it. The check after the single-file publish below stops the build if
# the exe carries any file this folder lacks.
if (Test-Path obj\notices) { Remove-Item obj\notices -Recurse -Force }
dotnet publish src\CloudLink\CloudLink.csproj -c Release -r win-x64 --self-contained -p:DebugType=none `
    -p:AutoIncludeCopyToPublishDirectoryItems=true -o obj\notices\publish -nologo -v q @idArgs
if ($LASTEXITCODE -ne 0) { throw 'Publish failed.' }
try {
    $version = ([xml](Get-Content Directory.Build.props -Raw)).SelectSingleNode('/Project/PropertyGroup/Version').InnerText.Trim()
    # The commit as the program shows it, when the build runs in a git checkout.
    $commit = ''
    try { $head = git rev-parse HEAD 2>$null; if ($LASTEXITCODE -eq 0 -and $head) { $commit = " ($("$head".Substring(0, 7)))" } } catch { }
    $notices = & (Join-Path $PSScriptRoot 'tools\make-notices.ps1') -Publish obj\notices\publish `
        -Assets src\CloudLink\obj\project.assets.json -Rid win-x64 -Out obj\notices\THIRD-PARTY-NOTICES.txt `
        -Heading "CloudLink $version$commit"
    # The files the notices were made from, by path (a hashtable ignores case, as Windows does).
    $root = (Resolve-Path obj\notices\publish).Path
    $checked = @{}
    foreach ($file in Get-ChildItem -LiteralPath $root -Recurse -File -Force) { $checked[$file.FullName.Substring($root.Length + 1)] = $true }
}
finally {
    # About 150 MB, made for this check only.
    if (Test-Path obj\notices\publish) { Remove-Item obj\notices\publish -Recurse -Force }
}

if (Test-Path publish) { Remove-Item publish -Recurse -Force }
# One self-contained file. The Windows App SDK needs every file unpacked beside the program at start
# (IncludeAllContentForSelfExtract), not only the native DLLs. WindowsAppSDKSelfContained and the other WinUI
# settings live in the project file: given here they would also reach CloudLink.Core, which refuses them.
dotnet publish src\CloudLink\CloudLink.csproj -c Release -r win-x64 --self-contained `
    -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:IncludeAllContentForSelfExtract=true `
    -p:EnableCompressionInSingleFile=true -p:DebugType=none -o publish -nologo -v q @idArgs
if ($LASTEXITCODE -ne 0) { throw 'Publish failed.' }
$exe = Join-Path $PSScriptRoot 'publish\CloudLink.exe'
# The release is that one file: anything beside it would be missing from a download of the exe alone.
$made = @(Get-ChildItem publish -Recurse -File)
if ($made.Count -ne 1 -or $made[0].FullName -ne $exe) {
    throw "The publish should be CloudLink.exe alone, but holds: $(($made | ForEach-Object { $_.FullName.Substring($PSScriptRoot.Length + 1) }) -join ', ')"
}
# Every file inside the exe must be one the notices were made from. The exe carries the program's PRI as
# resources.pri (see CloudLink.csproj), which the folder publish calls CloudLink.pri.
$unchecked = @(Get-BundledFile $exe | Where-Object {
    -not ($checked.ContainsKey($_) -or ($_ -eq 'resources.pri' -and $checked.ContainsKey('CloudLink.pri')))
})
if ($unchecked) {
    # Never leave something that looks like a finished release.
    Move-Item $exe (Join-Path $PSScriptRoot 'publish\CloudLink.UNCHECKED.exe') -Force
    throw "CloudLink.exe carries files that the folder publish for the notices lacks, so their licence was not checked: $($unchecked -join ', '). Find out why that publish leaves them out."
}

if ($cert) {
    try {
        # The timestamp keeps the signature valid after the certificate itself expires.
        $result = Set-AuthenticodeSignature -FilePath $exe -Certificate $cert -HashAlgorithm SHA256 `
            -TimestampServer 'http://timestamp.digicert.com'
        if (-not $result.SignerCertificate) { throw "Signing failed: $($result.StatusMessage)" }
        $check = Get-AuthenticodeSignature $exe
        if (-not $check.SignerCertificate) { throw 'The exe carries no signature after signing.' }
        if (-not $check.TimeStamperCertificate) { throw 'The signature has no timestamp (timestamp server unreachable?). Run the build again.' }
    }
    catch {
        # Never leave something that looks like a finished release.
        Move-Item $exe (Join-Path $PSScriptRoot 'publish\CloudLink.UNSIGNED.exe') -Force
        throw
    }
    $selfSigned = $cert.Subject -eq $cert.Issuer
    if ($selfSigned) {
        # The public half, for anyone who decides to trust this publisher on their own PC.
        Export-Certificate -Cert $cert -FilePath publish\CloudLink-signing.cer | Out-Null
    }
    Write-Host "Signed by '$($cert.Subject)'$(if ($selfSigned) { ' (self-signed: Windows will still say Unknown publisher)' })"
}

# Checksums let anyone confirm that a download is the file that was built here.
$hash = (Get-FileHash $exe -Algorithm SHA256).Hash.ToLowerInvariant()
# Written with a Unix line ending: older versions of sha256sum reject a file that ends in CR LF.
[IO.File]::WriteAllText((Join-Path $PSScriptRoot 'publish\SHA256SUMS.txt'), "$hash  CloudLink.exe`n")
# The licences, for the release page beside the exe. SHA256SUMS.txt keeps its one line: the notices are plain
# text, and a second line would make sha256sum -c fail for anyone who downloads the exe alone.
Copy-Item obj\notices\THIRD-PARTY-NOTICES.txt publish\

$sig = Get-AuthenticodeSignature $exe
[pscustomobject]@{
    File      = $exe
    Version   = (Get-Item $exe).VersionInfo.ProductVersion
    MB        = [math]::Round((Get-Item $exe).Length / 1MB, 1)
    Signature = if ($sig.SignerCertificate) { "$($sig.SignerCertificate.Subject) [$($sig.Status)]" } else { 'none' }
    Timestamp = if ($sig.TimeStamperCertificate) { 'yes' } else { 'no' }
    SHA256    = $hash
    Notices   = "publish\THIRD-PARTY-NOTICES.txt ($($notices.Components) components)"
} | Format-List
