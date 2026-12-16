[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$MakeNsisPath,
    [Parameter(Mandatory)][string]$NsisLicenseDirectory,
    [Parameter(Mandatory)][string]$PortableZip,
    [Parameter(Mandatory)][ValidatePattern('\A[0-9a-fA-F]{64}\z')][string]$PortableSha256,
    [Parameter(Mandatory)][ValidatePattern('\A(?:0|[1-9][0-9]{0,4})(?:\.(?:0|[1-9][0-9]{0,4})){2}\z')][string]$Version
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
foreach ($number in $Version.Split('.')) {
    if ([int]$number -gt 65535) { throw 'Version component exceeds the Windows version limit.' }
}

# All names end up in NSIS source. Reject metacharacters, aliases and device names.
function Assert-PayloadPath([string]$RelativePath) {
    foreach ($segment in $RelativePath.Split('\')) {
        if ($segment -cnotmatch '\A[A-Za-z0-9_.-][A-Za-z0-9_. -]*\z' -or
            $segment -match '[. ]\z|\A(?:con|prn|aux|nul|com[0-9]|lpt[0-9]) *(?:\.|\z)') {
            throw 'Invalid payload path.'
        }
    }
}

function Assert-PortableArchive($ArchivePath) {
    $zip = [IO.Compression.ZipFile]::OpenRead($ArchivePath)
    try {
        $paths = [Collections.Generic.HashSet[string]]::new([StringComparer]::OrdinalIgnoreCase)
        $files = [Collections.Generic.HashSet[string]]::new([StringComparer]::OrdinalIgnoreCase)
        foreach ($entry in $zip.Entries) {
            $path = $entry.FullName.Replace('/', '\')
            $directory = $path.EndsWith('\')
            if ($directory) { $path = $path.Substring(0, $path.Length - 1) }
            Assert-PayloadPath $path
            # Only ordinary files and directories, including ZIPs with Unix mode bits.
            $kind = ($entry.ExternalAttributes -shr 16) -band 0xf000
            if (($entry.ExternalAttributes -band 0x400) -or $kind -notin 0,0x4000,0x8000 -or
                !$paths.Add($path) -or $path -match '\A(?:Uninstall\.exe|Licenses\\NSIS-3\.13)(?:\\|\z)') {
                throw 'Unsupported or conflicting ZIP entry.'
            }
            if (!$directory) { [void]$files.Add($path) }
        }
        foreach ($path in $paths) {
            $parent = [IO.Path]::GetDirectoryName($path)
            while ($parent) {
                if ($files.Contains($parent)) { throw 'ZIP file collides with a directory.' }
                $parent = [IO.Path]::GetDirectoryName($parent)
            }
        }
    } finally { $zip.Dispose() }
}

$root = (Get-Item -LiteralPath "$PSScriptRoot/../..").FullName
$compiler = Get-Item -LiteralPath $MakeNsisPath
if ($compiler.Name -ne 'makensis.exe' -or (& $compiler.FullName /VERSION) -notmatch '^v?3\.13($|[-.])') {
    throw 'Expected makensis.exe from NSIS 3.13.'
}
$licenses = @(Get-ChildItem -LiteralPath $NsisLicenseDirectory -File -Force)
if (!$licenses.Count -or !(Test-Path -LiteralPath $NsisLicenseDirectory -PathType Container)) {
    throw 'Missing NSIS license notices.'
}
$stage = Join-Path $root ('.artifacts/installer-' + [guid]::NewGuid().ToString('N'))
$payload = Join-Path $stage 'payload'
$archive = Join-Path $stage 'portable.zip'
$output = Join-Path $stage "MonitoringPC365-$Version-setup-win-x64.exe"
if ($stage -match '[$!]') { throw 'Unsupported NSIS build directory.' }
New-Item -ItemType Directory -Path $stage | Out-Null
Copy-Item -LiteralPath $PortableZip -Destination $archive
if ((Get-FileHash -LiteralPath $archive -Algorithm SHA256).Hash -ne $PortableSha256) {
    throw 'Unexpected portable ZIP hash.'
}
Add-Type -AssemblyName System.IO.Compression,System.IO.Compression.FileSystem
Assert-PortableArchive $archive
[IO.Compression.ZipFile]::ExtractToDirectory($archive, $payload)
$app = [Diagnostics.FileVersionInfo]::GetVersionInfo("$payload\MonitoringPC365.exe")
if ($app.ProductName -cne 'MonitoringPC365' -or $app.FileVersion -cne "$Version.0" -or
    ($app.ProductVersion -split '\+', 2)[0] -cne $Version) {
    throw 'Unexpected application name or version.'
}
$english = [Reflection.AssemblyName]::GetAssemblyName("$payload\en\MonitoringPC365.resources.dll")
if ($english.Name -cne 'MonitoringPC365.resources' -or $english.CultureName -cne 'en' -or
    $english.Version.ToString() -ne "$Version.0") {
    throw 'Unexpected English resource assembly.'
}
$noticePath = Join-Path $payload 'Licenses/NSIS-3.13'
New-Item -ItemType Directory -Path $noticePath | Out-Null
foreach ($notice in $licenses) {
    Assert-PayloadPath $notice.Name
    if (($notice.Attributes -band [IO.FileAttributes]::ReparsePoint) -or $notice.Extension -notin '.txt','.md','.html','.htm','') {
        throw "Unexpected license file: $($notice.Name)"
    }
    Copy-Item -LiteralPath $notice.FullName -Destination $noticePath
}

# One manifest for packaging and removal, including intermediate directories.
$entries = Get-ChildItem -LiteralPath $payload -Recurse -Force -ErrorAction Stop
foreach ($entry in $entries) {
    if ($entry.Attributes -band [IO.FileAttributes]::ReparsePoint) { throw 'Unexpected reparse point.' }
    Assert-PayloadPath $entry.FullName.Substring($payload.Length + 1)
}
# Check each parent for reparse points before accessing its children.
$directories = $entries | Where-Object PSIsContainer | Sort-Object FullName
$files = $entries | Where-Object { !$_.PSIsContainer -and $_.FullName -ne "$payload\MonitoringPC365.exe" }
$manifest = @(
    '!macro CheckDirectories'
    foreach ($dir in $directories) {
        '  !insertmacro CheckDirectory "$INSTDIR\{0}"' -f $dir.FullName.Substring($payload.Length + 1)
    }
    '!macroend'
    '!macro RemovePayload'
    foreach ($file in $files) {
        '  Delete "$INSTDIR\{0}"' -f $file.FullName.Substring($payload.Length + 1)
    }
    '!macroend'
    '!macro RemoveEmptyDirectories'
    foreach ($dir in ($directories | Sort-Object FullName -Descending)) {
        '  RMDir "$INSTDIR\{0}"' -f $dir.FullName.Substring($payload.Length + 1)
    }
    '!macroend'
)
Set-Content -LiteralPath "$stage/manifest.nsh" -Value $manifest -Encoding UTF8
if (Test-Path -LiteralPath $output) { throw 'Output already exists.' }
& $compiler.FullName /NOCONFIG /WX /V2 "/DStage=$stage" "/DOutput=$output" "/DAppVersion=$Version" "$PSScriptRoot/MonitoringPC365.nsi"
if ($LASTEXITCODE -ne 0 -or !(Test-Path -LiteralPath $output -PathType Leaf)) {
    throw 'NSIS compilation failed.'
}
$hash = Get-FileHash -LiteralPath $output -Algorithm SHA256
$line = '{0}  {1}' -f $hash.Hash.ToLowerInvariant(), [IO.Path]::GetFileName($output)
Set-Content -LiteralPath "$output.sha256" -Value $line -Encoding Ascii
$hash
