[CmdletBinding()]
param(
    [switch]$Test,
    [switch]$Run,
    [switch]$DryRun
)

$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$dist = Join-Path $root 'bin'
New-Item -ItemType Directory -Path $dist -Force | Out-Null

$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) {
    $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe'
}
if (-not (Test-Path $csc)) {
    throw 'The Windows .NET Framework C# compiler was not found.'
}

$icon = Join-Path $root 'assets\DimTide.ico'
if (-not (Test-Path $icon)) {
    & (Join-Path $root 'tools\New-Icon.ps1')
}

$exe = Join-Path $dist 'DimTide.exe'
Push-Location $root
try {
    # Relative arguments avoid Windows PowerShell 5.1 native quoting bugs.
    $sources = Get-ChildItem '.\src' -Filter '*.cs' -Recurse |
        ForEach-Object { $_.FullName.Substring($root.Length + 1) }
    $references = @(
        'System.dll',
        'System.Core.dll',
        'System.Drawing.dll',
        'System.Runtime.Serialization.dll',
        'System.Windows.Forms.dll',
        'System.Xaml.dll'
    ) | ForEach-Object { '/reference:' + $_ }
    $framework = Split-Path $csc -Parent
    $references += @(
        ('/reference:' + (Join-Path $framework 'WPF\WindowsBase.dll')),
        ('/reference:' + (Join-Path $framework 'WPF\PresentationCore.dll')),
        ('/reference:' + (Join-Path $framework 'WPF\PresentationFramework.dll'))
    )

    $compileArgs = @(
        '/nologo',
        '/target:winexe',
        '/platform:anycpu',
        '/optimize+',
        '/debug-',
        '/langversion:5',
        '/out:bin\DimTide.exe',
        '/win32icon:assets\DimTide.ico',
        '/win32manifest:src\app.manifest',
        '/resource:src\MainWindow.xaml,DimTide.MainWindow.xaml',
        '/resource:assets\DimTide.ico,DimTide.Icon.ico'
    ) + $references + $sources

    & $csc $compileArgs
    if ($LASTEXITCODE -ne 0) {
        throw "Build failed with exit code $LASTEXITCODE"
    }
    Write-Host "Built: $exe" -ForegroundColor Green

    if ($Test) {
        $testExe = Join-Path $dist 'DimTide.Tests.exe'
        $testArgs = @(
            '/nologo',
            '/target:exe',
            '/platform:anycpu',
            '/optimize+',
            '/langversion:5',
            '/out:bin\DimTide.Tests.exe',
            '/reference:bin\DimTide.exe',
            '/reference:System.dll'
        ) + (Get-ChildItem '.\tests' -Filter '*.cs' |
            ForEach-Object { $_.FullName.Substring($root.Length + 1) })

        & $csc $testArgs
        if ($LASTEXITCODE -ne 0) {
            throw "Test build failed with exit code $LASTEXITCODE"
        }
        & $testExe
        if ($LASTEXITCODE -ne 0) {
            throw "Tests failed with exit code $LASTEXITCODE"
        }
    }
}
finally {
    Pop-Location
}

if ($Run) {
    $runArgs = @()
    if ($DryRun) { $runArgs += '--dry-run' }
    Start-Process -FilePath $exe -ArgumentList $runArgs
}
