[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$MakeNsisPath,
    [Parameter(Mandatory)][string]$NsisLicenseDirectory
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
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
$output = Join-Path $stage 'MonitoringPC365-1.0.0-setup-win-x64.exe'
New-Item -ItemType Directory -Path $stage | Out-Null
Copy-Item -LiteralPath "$root/releases/1.0.0/MonitoringPC365-1.0.0-portable-win-x64.zip" -Destination $archive
if ((Get-FileHash -LiteralPath $archive -Algorithm SHA256).Hash -ne '6da4e13126281ec12c8ee8967396a2d7e6639a8216a7997c4b8a5ae329a080af') {
    throw 'Unexpected portable ZIP hash.'
}
Add-Type -AssemblyName System.IO.Compression.FileSystem
[IO.Compression.ZipFile]::ExtractToDirectory($archive, $payload)
$noticePath = Join-Path $payload 'Licenses/NSIS-3.13'
New-Item -ItemType Directory -Path $noticePath | Out-Null
foreach ($notice in $licenses) {
    if ($notice.Name -notmatch '^[a-zA-Z0-9._ -]+$' -or $notice.Extension -notin '.txt','.md','.html','.htm','') {
        throw "Unexpected license file: $($notice.Name)"
    }
    Copy-Item -LiteralPath $notice.FullName -Destination $noticePath
}

# One manifest for packaging and removal, including intermediate directories.
$entries = Get-ChildItem -LiteralPath $payload -Recurse -Force
$directories = $entries | Where-Object PSIsContainer | Sort-Object FullName -Descending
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
    foreach ($dir in $directories) {
        '  RMDir "$INSTDIR\{0}"' -f $dir.FullName.Substring($payload.Length + 1)
    }
    '!macroend'
)
Set-Content -LiteralPath "$stage/manifest.nsh" -Value $manifest -Encoding UTF8
if (Test-Path -LiteralPath $output) { throw 'Output already exists.' }
& $compiler.FullName /NOCONFIG /WX /V2 "/DStage=$stage" "/DOutput=$output" "$PSScriptRoot/MonitoringPC365.nsi"
if ($LASTEXITCODE -ne 0 -or !(Test-Path -LiteralPath $output -PathType Leaf)) {
    throw 'NSIS compilation failed.'
}
$hash = Get-FileHash -LiteralPath $output -Algorithm SHA256
$line = '{0}  {1}' -f $hash.Hash.ToLowerInvariant(), [IO.Path]::GetFileName($output)
Set-Content -LiteralPath "$output.sha256" -Value $line -Encoding Ascii
$hash
