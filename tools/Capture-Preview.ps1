$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
Add-Type -AssemblyName UIAutomationClient
Add-Type -AssemblyName UIAutomationTypes
Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
public static class DimTideCaptureNative
{
    [StructLayout(LayoutKind.Sequential)]
    public struct RECT { public int Left, Top, Right, Bottom; }
    [DllImport("user32.dll")]
    public static extern bool GetWindowRect(IntPtr hWnd, out RECT rect);
    [DllImport("user32.dll")]
    public static extern bool PrintWindow(IntPtr hWnd, IntPtr hdc, uint flags);
    [DllImport("user32.dll")]
    public static extern bool IsWindowVisible(IntPtr hWnd);
    [DllImport("user32.dll")]
    public static extern bool SetCursorPos(int x, int y);
}
'@

if (Get-Process DimTide -ErrorAction SilentlyContinue) {
    throw 'Close existing DimTide instances before capturing previews.'
}

$root = Split-Path $PSScriptRoot -Parent
$exe = Join-Path $root 'bin\DimTide.exe'
$statePath = Join-Path $env:LOCALAPPDATA 'DimTide\state.json'
$stateBackup = $null
if (Test-Path $statePath) {
    $stateBackup = [System.IO.File]::ReadAllBytes($statePath)
}
$process = $null
$text = [System.IO.File]::ReadAllText((Join-Path $PSScriptRoot 'social-text.json'),
    [System.Text.Encoding]::UTF8) | ConvertFrom-Json

function Wait-Window([int]$processId, [string]$automationId) {
    for ($i = 0; $i -lt 60; $i++) {
        $processCondition = New-Object System.Windows.Automation.PropertyCondition(
            [System.Windows.Automation.AutomationElement]::ProcessIdProperty, $processId)
        $idCondition = New-Object System.Windows.Automation.PropertyCondition(
            [System.Windows.Automation.AutomationElement]::AutomationIdProperty, $automationId)
        $condition = New-Object System.Windows.Automation.AndCondition($processCondition, $idCondition)
        $window = [System.Windows.Automation.AutomationElement]::RootElement.FindFirst(
            [System.Windows.Automation.TreeScope]::Children, $condition)
        if ($window) { return $window }
        Start-Sleep -Milliseconds 250
    }
    throw ('Window did not appear: ' + $automationId)
}

function Capture-Window($window, [string]$target, [switch]$FromScreen) {
    $handle = [IntPtr]$window.Current.NativeWindowHandle
    $rect = New-Object DimTideCaptureNative+RECT
    [DimTideCaptureNative]::GetWindowRect($handle, [ref]$rect) | Out-Null
    $width = $rect.Right - $rect.Left
    $height = $rect.Bottom - $rect.Top
    if ($width -le 0 -or $height -le 0) { throw 'Window has no drawable area.' }
    $bitmap = New-Object System.Drawing.Bitmap $width, $height
    $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
    $hdc = $graphics.GetHdc()
    $printed = $false
    if (-not $FromScreen) {
        $printed = [DimTideCaptureNative]::PrintWindow($handle, $hdc, 2)
    }
    $graphics.ReleaseHdc($hdc)
    if (-not $printed) {
        $graphics.CopyFromScreen($rect.Left, $rect.Top, 0, 0, $bitmap.Size)
    }
    $bitmap.Save($target, [System.Drawing.Imaging.ImageFormat]::Png)
    $graphics.Dispose()
    $bitmap.Dispose()
    Write-Host "Preview saved: $target ($width x $height)"
}

try {
    $previewDue = [DateTime]::Now.AddDays(2).Date.AddHours(23).AddMinutes(30)
    $mainArguments = '--dry-run --at "' + $previewDue.ToString('yyyy-MM-dd HH:mm') + '"'
    $process = Start-Process -FilePath $exe -ArgumentList $mainArguments -PassThru
    $main = Wait-Window $process.Id 'MainWindow'
    Start-Sleep -Seconds 1
    Capture-Window $main (Join-Path $root 'assets\preview.png')

    $dateCondition = New-Object System.Windows.Automation.PropertyCondition(
        [System.Windows.Automation.AutomationElement]::AutomationIdProperty, 'AbsoluteDatePicker')
    $datePicker = $main.FindFirst([System.Windows.Automation.TreeScope]::Descendants, $dateCondition)
    if (-not $datePicker) { throw 'Absolute date picker was not found.' }
    $datePicker.GetCurrentPattern([System.Windows.Automation.ExpandCollapsePattern]::Pattern).Expand()
    Start-Sleep -Seconds 1
    $mainBounds = $main.Current.BoundingRectangle
    [DimTideCaptureNative]::SetCursorPos([int]$mainBounds.Left + 30, [int]$mainBounds.Top + 30) | Out-Null
    Start-Sleep -Seconds 1
    Capture-Window $main (Join-Path $root 'assets\calendar-preview.png') -FromScreen
    $datePicker.GetCurrentPattern([System.Windows.Automation.ExpandCollapsePattern]::Pattern).Collapse()
    Start-Sleep -Milliseconds 300
    $process.CloseMainWindow() | Out-Null
    if (-not $process.WaitForExit(5000)) {
        Stop-Process -Id $process.Id -ErrorAction SilentlyContinue
    }
    $process = $null

    $arguments = '--dry-run --in 45m --start --mini --note "' + $text.previewNote + '"'
    $process = Start-Process -FilePath $exe -ArgumentList $arguments -PassThru
    $mini = Wait-Window $process.Id 'MiniWindow'
    Start-Sleep -Seconds 1
    Capture-Window $mini (Join-Path $root 'assets\mini-preview.png')

    $expandCondition = New-Object System.Windows.Automation.PropertyCondition(
        [System.Windows.Automation.AutomationElement]::AutomationIdProperty, 'MiniExpandButton')
    $expand = $mini.FindFirst([System.Windows.Automation.TreeScope]::Descendants, $expandCondition)
    if (-not $expand) { throw 'Mini expand button was not found.' }
    $expand.GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke()
    $main = Wait-Window $process.Id 'MainWindow'
    Start-Sleep -Milliseconds 500
    Capture-Window $main (Join-Path $root 'assets\running-preview.png')
}
finally {
    if ($process -and -not $process.HasExited) {
        Stop-Process -Id $process.Id -ErrorAction SilentlyContinue
    }
    if ($null -ne $stateBackup) {
        [System.IO.File]::WriteAllBytes($statePath, $stateBackup)
    }
    elseif (Test-Path $statePath) {
        Remove-Item $statePath -Force
    }
}
