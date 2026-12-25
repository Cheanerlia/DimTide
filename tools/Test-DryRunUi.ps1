$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName UIAutomationClient
Add-Type -AssemblyName UIAutomationTypes

if (Get-Process DimTide -ErrorAction SilentlyContinue) {
    throw 'Close existing DimTide instances before running this UI test.'
}

$root = Split-Path $PSScriptRoot -Parent
$exe = Join-Path $root 'bin\DimTide.exe'
$statePath = Join-Path $env:LOCALAPPDATA 'DimTide\state.json'
$stateBackup = $null
if (Test-Path $statePath) {
    $stateBackup = [System.IO.File]::ReadAllBytes($statePath)
}
$appProcess = $null
try {
    $appProcess = Start-Process -FilePath $exe -ArgumentList '--dry-run' -PassThru
    $window = $null
    for ($i = 0; $i -lt 60 -and -not $window; $i++) {
        Start-Sleep -Milliseconds 250
        $condition = New-Object System.Windows.Automation.PropertyCondition(
            [System.Windows.Automation.AutomationElement]::ProcessIdProperty,
            $appProcess.Id)
        $window = [System.Windows.Automation.AutomationElement]::RootElement.FindFirst(
            [System.Windows.Automation.TreeScope]::Children, $condition)
    }
    if (-not $window) { throw 'Main window did not appear.' }

    function Find-ById([string]$id) {
        $condition = New-Object System.Windows.Automation.PropertyCondition(
            [System.Windows.Automation.AutomationElement]::AutomationIdProperty, $id)
        return $window.FindFirst([System.Windows.Automation.TreeScope]::Descendants, $condition)
    }

    $hours = Find-ById 'HoursInput'
    $minutes = Find-ById 'MinutesInput'
    $seconds = Find-ById 'SecondsInput'
    $action = Find-ById 'ActionButton'
    $time = Find-ById 'TimeText'
    $status = Find-ById 'StatusText'
    if (-not $hours -or -not $minutes -or -not $seconds -or -not $action) {
        throw 'Required controls were not found through UI Automation.'
    }

    $hours.GetCurrentPattern([System.Windows.Automation.ValuePattern]::Pattern).SetValue('0')
    $minutes.GetCurrentPattern([System.Windows.Automation.ValuePattern]::Pattern).SetValue('0')
    $seconds.GetCurrentPattern([System.Windows.Automation.ValuePattern]::Pattern).SetValue('8')
    $initialActionName = $action.Current.Name
    $initialStatus = $status.Current.Name
    $action.GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke()

    Start-Sleep -Seconds 2
    Write-Output ('Running display: ' + $time.Current.Name)
    Start-Sleep -Seconds 9

    $finalStatus = $status.Current.Name
    Write-Output ('Final status: ' + $finalStatus)
    if ($action.Current.Name -ne $initialActionName) {
        throw 'The action did not return to its idle state.'
    }
    if ($finalStatus -eq $initialStatus) {
        throw 'The completion status did not change.'
    }

    $state = Get-Content $statePath -Raw | ConvertFrom-Json
    if ([long]$state.dueUtcTicks -ne 0) {
        throw 'The persisted deadline was not cleared.'
    }
    Write-Output '[PASS] Eight-second dry-run completed; no power command was executed.'
}
finally {
    if ($appProcess -and -not $appProcess.HasExited) {
        $appProcess.CloseMainWindow() | Out-Null
        if (-not $appProcess.WaitForExit(5000)) {
            Stop-Process -Id $appProcess.Id -ErrorAction SilentlyContinue
        }
    }
    if ($null -ne $stateBackup) {
        [System.IO.File]::WriteAllBytes($statePath, $stateBackup)
    }
    elseif (Test-Path $statePath) {
        Remove-Item $statePath -Force
    }
}
