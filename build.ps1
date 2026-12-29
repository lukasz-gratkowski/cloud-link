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

# The licences of what the exe carries. A folder publish of the same program holds the files the single file
# bundles, and tools\make-notices.ps1 matches each of them to the NuGet package it came from. A file whose
# licence is unknown stops the build here, before anything is in publish\.
if (Test-Path obj\notices) { Remove-Item obj\notices -Recurse -Force }
dotnet publish src\CloudLink\CloudLink.csproj -c Release -r win-x64 --self-contained -p:DebugType=none `
    -o obj\notices\publish -nologo -v q @idArgs
if ($LASTEXITCODE -ne 0) { throw 'Publish failed.' }
try {
    $version = ([xml](Get-Content Directory.Build.props -Raw)).SelectSingleNode('/Project/PropertyGroup/Version').InnerText.Trim()
    # The commit as the program shows it, when the build runs in a git checkout.
    $commit = ''
    try { $head = git rev-parse HEAD 2>$null; if ($LASTEXITCODE -eq 0 -and $head) { $commit = " ($("$head".Substring(0, 7)))" } } catch { }
    $notices = & (Join-Path $PSScriptRoot 'tools\make-notices.ps1') -Publish obj\notices\publish `
        -Assets src\CloudLink\obj\project.assets.json -Rid win-x64 -Out obj\notices\THIRD-PARTY-NOTICES.txt `
        -Heading "CloudLink $version$commit"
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
