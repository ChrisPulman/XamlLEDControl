[CmdletBinding(DefaultParameterSetName = 'Layout')]
param(
    [Parameter(Mandatory)][string]$Directory,
    [Parameter(Mandatory)][ValidatePattern('^\d+\.\d+\.\d+(-(alpha|beta|rc)\.\d+)?$')][string]$Version,
    [Parameter(Mandatory, ParameterSetName = 'Sign')][ValidateNotNullOrEmpty()][string]$SafeSign,
    [Parameter(Mandatory, ParameterSetName = 'Verify')][switch]$Verify
)

$ErrorActionPreference = 'Stop'
$frameworks = @{
    'XamlLEDControl.Avalonia' = 'net10.0', 'net11.0'
    'XamlLEDControl.WinUI' = 'net10.0-windows10.0.19041', 'net11.0-windows10.0.19041'
    'XamlLEDControl.WPF' = 'net462', 'net47', 'net471', 'net472', 'net48', 'net481', 'net10.0-windows7.0', 'net11.0-windows7.0'
}

function Assert-AssemblySignature($Entry) {
    $file = Join-Path $scratch.FullName "$([guid]::NewGuid()).dll"
    [IO.Compression.ZipFileExtensions]::ExtractToFile($Entry, $file)
    & $signTool verify /pa /tw $file
    if ($LASTEXITCODE) { throw "Invalid or missing timestamped signature on $($Entry.FullName)." }
    $signature = Get-AuthenticodeSignature -LiteralPath $file
    if ($signature.Status -ne 'Valid' -or !$signature.TimeStamperCertificate -or
        $signature.SignerCertificate.GetCertHashString('SHA256') -ne $fingerprint) {
        throw "Unexpected signing certificate or timestamp on $($Entry.FullName)."
    }
}

function Assert-PackageLayout([string]$Id, [string]$Path, [switch]$Signed) {
    $expected = @("$Id.nuspec", '_rels/.rels', '[Content_Types].xml', 'README.md', 'xamlled.png', 'LICENSE/LICENSE')
    foreach ($tfm in $frameworks[$Id]) {
        $expected += "lib/$tfm/$Id.dll", "lib/$tfm/$Id.xml"
        if ($Id -eq 'XamlLEDControl.WinUI') { $expected += "lib/$tfm/$Id.pri" }
    }
    if ($Signed) { $expected += '.signature.p7s' }

    $archive = [IO.Compression.ZipFile]::OpenRead($Path)
    try {
        # Reject missing, duplicate or extra files, including unrecognised executable content.
        $metadata = @($archive.Entries.FullName -cmatch '^package/services/metadata/core-properties/[^/]+\.psmdcp$')
        if ($metadata.Count -ne 1 -or (Compare-Object ($expected + $metadata) $archive.Entries.FullName -CaseSensitive)) {
            throw "Unexpected package contents in $Path."
        }
        $reader = [IO.StreamReader]::new($archive.GetEntry("$Id.nuspec").Open())
        try { [xml]$manifest = $reader.ReadToEnd() } finally { $reader.Dispose() }
        if ($manifest.package.metadata.id -cne $Id -or $manifest.package.metadata.version -cne $Version) {
            throw "Unexpected package identity in $Path."
        }
        if ($Signed) {
            foreach ($entry in $archive.Entries) {
                if ($entry.Name.EndsWith('.dll')) { Assert-AssemblySignature $entry }
            }
        }
    }
    finally { $archive.Dispose() }
}

$packages = @($frameworks.Keys | Sort-Object | ForEach-Object { "$_.$Version.nupkg" })
$files = @(Get-ChildItem -LiteralPath $Directory -File -Force)
if ($files.Count -ne $packages.Count -or (Compare-Object $packages $files.Name -CaseSensitive)) {
    throw "Expected exactly the three XamlLEDControl packages for $Version."
}
$paths = @($files.FullName)
if (!$Verify) {
    foreach ($id in $frameworks.Keys) {
        Assert-PackageLayout $id (Join-Path $Directory "$id.$Version.nupkg")
    }
    Write-Host "Verified all three unsigned package layouts for $Version."
    if ($PSCmdlet.ParameterSetName -eq 'Layout') { return }
}

$fingerprint = ($env:CERTUM_CERT_FINGERPRINT -replace '[:\s]', '').ToUpperInvariant()
if ($fingerprint -cnotmatch '^[A-F0-9]{64}$') { throw 'CERTUM_CERT_FINGERPRINT must be a SHA-256 fingerprint.' }
$signTool = Get-ChildItem "${env:ProgramFiles(x86)}\Windows Kits\10\bin\*\x64\signtool.exe" |
    Sort-Object { [version]$_.Directory.Parent.Name } -Descending | Select-Object -First 1 -ExpandProperty FullName
if (!$signTool) { throw 'Windows SDK SignTool was not found.' }

if (!$Verify) {
    if ([string]::IsNullOrWhiteSpace($env:CERTUM_USER_ID) -or [string]::IsNullOrWhiteSpace($env:CERTUM_OTP_URI)) {
        throw 'Set CERTUM_USER_ID and CERTUM_OTP_URI in the release environment.'
    }
    $env:CERTUM_CERT_FINGERPRINT = $fingerprint
    $env:CERTUM_OTP_URI = $env:CERTUM_OTP_URI.Trim()
    # Specify the account explicitly so SafeSign never uses the Windows runner's USERNAME.
    # SafeSign signs the contained assemblies before signing the NuGet archive.
    & $SafeSign sign @paths --provider certum --hash SHA256 --timestamp-url http://time.certum.pl --provider-option "email=$($env:CERTUM_USER_ID.Trim())"
    if ($LASTEXITCODE) { throw 'Certum signing failed.' }
}

$scratch = [IO.Directory]::CreateTempSubdirectory('xamlled-verify-')
try {
    foreach ($id in $frameworks.Keys) {
        $path = Join-Path $Directory "$id.$Version.nupkg"
        $result = dotnet nuget verify $path --all --certificate-fingerprint $fingerprint --verbosity detailed 2>&1
        $code = $LASTEXITCODE
        $result | Write-Host
        if ($code -or $result -match 'NU30\d\d') { throw "NuGet signature or timestamp verification failed for $id." }
        Assert-PackageLayout $id $path -Signed
    }
}
finally { $scratch.Delete($true) }
