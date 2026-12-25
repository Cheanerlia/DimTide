[CmdletBinding()]
param(
    [string]$Version = '1.0.0'
)

$ErrorActionPreference = 'Stop'
if ($Version -notmatch '^\d+\.\d+\.\d+$') {
    throw 'Version must use semantic MAJOR.MINOR.PATCH format.'
}

$root = Split-Path $PSScriptRoot -Parent
& (Join-Path $root 'build.ps1') -Test
if ($LASTEXITCODE -ne 0) { throw 'Build or tests failed.' }

$release = Join-Path $root 'release'
$stage = Join-Path $release 'package'
New-Item -ItemType Directory -Path $stage -Force | Out-Null
Copy-Item (Join-Path $root 'bin\DimTide.exe') $stage -Force
Copy-Item (Join-Path $root 'README.md') $stage -Force
Copy-Item (Join-Path $root 'LICENSE') $stage -Force

$tag = 'v' + $Version
$zipName = "DimTide-$tag-windows.zip"
$zip = Join-Path $release $zipName
Compress-Archive -Path (Join-Path $stage '*') -DestinationPath $zip -Force

$exe = Join-Path $root 'bin\DimTide.exe'
$files = @($exe, $zip)
$lines = foreach ($file in $files) {
    $hash = (Get-FileHash $file -Algorithm SHA256).Hash.ToLowerInvariant()
    "$hash  $(Split-Path $file -Leaf)"
}
$sums = Join-Path $release 'SHA256SUMS.txt'
[System.IO.File]::WriteAllText($sums, (($lines -join "`n") + "`n"), [System.Text.Encoding]::ASCII)
Copy-Item $exe (Join-Path $release 'DimTide.exe') -Force

Write-Host "Release executable: $exe"
Write-Host "Release archive: $zip"
Write-Host "Checksums: $sums"
