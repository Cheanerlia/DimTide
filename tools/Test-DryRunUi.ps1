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
$check = [string][char]0x2713

function Find-ById($window, [string]$id) {
    $condition = New-Object System.Windows.Automation.PropertyCondition(
        [System.Windows.Automation.AutomationElement]::AutomationIdProperty, $id)
    return $window.FindFirst([System.Windows.Automation.TreeScope]::Descendants, $condition)
}

function Wait-Window([int]$processId, [string]$automationId) {
    for ($i = 0; $i -lt 80; $i++) {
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

function Invoke-Control($window, [string]$id) {
    $control = Find-ById $window $id
    if (-not $control) { throw ('Control not found: ' + $id) }
    $control.GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke()
}

function Close-App {
    if ($script:appProcess -and -not $script:appProcess.HasExited) {
        $script:appProcess.CloseMainWindow() | Out-Null
        if (-not $script:appProcess.WaitForExit(5000)) {
            Stop-Process -Id $script:appProcess.Id -ErrorAction SilentlyContinue
        }
    }
    $script:appProcess = $null
}

try {
    # Classic window: start an eight-second dry-run through UI Automation.
    $appProcess = Start-Process -FilePath $exe -ArgumentList '--dry-run' -PassThru
    $window = Wait-Window $appProcess.Id 'MainWindow'
    $hours = Find-ById $window 'HoursInput'
    $minutes = Find-ById $window 'MinutesInput'
    $seconds = Find-ById $window 'SecondsInput'
    $action = Find-ById $window 'ActionButton'
    $status = Find-ById $window 'StatusText'
    $author = Find-ById $window 'AuthorText'
    if (-not $hours -or -not $minutes -or -not $seconds -or -not $action -or -not $status) {
        throw 'Required main-window controls were not found.'
    }
    if (-not $author -or $author.Current.Name -ne 'by Cheanerlia') {
        throw 'The Cheanerlia author credit was not found.'
    }
    $hours.GetCurrentPattern([System.Windows.Automation.ValuePattern]::Pattern).SetValue('0')
    $minutes.GetCurrentPattern([System.Windows.Automation.ValuePattern]::Pattern).SetValue('0')
    $seconds.GetCurrentPattern([System.Windows.Automation.ValuePattern]::Pattern).SetValue('8')
    $initialActionName = $action.Current.Name
    $initialStatus = $status.Current.Name
    Invoke-Control $window 'ActionButton'
    Start-Sleep -Seconds 2
    $time = Find-ById $window 'TimeText'
    Write-Output ('Running display: ' + $time.Current.Name)
    Start-Sleep -Seconds 9
    if ($action.Current.Name -ne $initialActionName) {
        throw 'The main-window action did not return to idle.'
    }
    if ($status.Current.Name -eq $initialStatus) {
        throw 'The main-window completion status did not change.'
    }
    $state = Get-Content $statePath -Raw | ConvertFrom-Json
    if ([long]$state.dueUtcTicks -ne 0) {
        throw 'The persisted deadline was not cleared.'
    }

    # Power and schedule selectors expose a visible check mark and contextual hint.
    Invoke-Control $window 'ShutdownButton'
    Start-Sleep -Milliseconds 300
    $shutdownButton = Find-ById $window 'ShutdownButton'
    $hibernateButton = Find-ById $window 'HibernateButton'
    $modeHint = Find-ById $window 'ModeHint'
    $shutdownHint = $modeHint.Current.Name
    if ($shutdownButton.Current.Name.IndexOf($check) -lt 0 -or
        $hibernateButton.Current.Name.IndexOf($check) -ge 0 -or
        [string]::IsNullOrWhiteSpace($shutdownHint)) {
        throw 'The shutdown selection did not update its check mark and hint.'
    }
    Invoke-Control $window 'HibernateButton'
    Start-Sleep -Milliseconds 300
    if ($hibernateButton.Current.Name.IndexOf($check) -lt 0 -or
        $shutdownButton.Current.Name.IndexOf($check) -ge 0 -or
        $modeHint.Current.Name -eq $shutdownHint) {
        throw 'The hibernate selection did not update its check mark and hint.'
    }
    Write-Output '[PASS] Power selection check marks and contextual hints.'

    # Calendar editor: past-time feedback, tomorrow shortcut and absolute start/cancel.
    Invoke-Control $window 'AbsoluteModeButton'
    Start-Sleep -Milliseconds 300
    $absoluteButton = Find-ById $window 'AbsoluteModeButton'
    $durationButton = Find-ById $window 'DurationModeButton'
    $scheduleHint = Find-ById $window 'ScheduleHint'
    $absoluteHint = $scheduleHint.Current.Name
    if ($absoluteButton.Current.Name.IndexOf($check) -lt 0 -or
        $durationButton.Current.Name.IndexOf($check) -ge 0 -or
        [string]::IsNullOrWhiteSpace($absoluteHint)) {
        throw 'The absolute schedule selection did not update its check mark and hint.'
    }
    $datePicker = Find-ById $window 'AbsoluteDatePicker'
    $absoluteHour = Find-ById $window 'AbsoluteHourInput'
    $absoluteMinute = Find-ById $window 'AbsoluteMinuteInput'
    if (-not $datePicker -or -not $absoluteHour -or -not $absoluteMinute) {
        throw 'The calendar date and time controls were not found.'
    }
    Invoke-Control $window 'TodayButton'
    $absoluteHour.GetCurrentPattern([System.Windows.Automation.ValuePattern]::Pattern).SetValue('00')
    $absoluteMinute.GetCurrentPattern([System.Windows.Automation.ValuePattern]::Pattern).SetValue('00')
    Start-Sleep -Milliseconds 400
    if ($time.Current.Name -ne '--:--') {
        throw 'A past time today was not rejected in the preview.'
    }
    Invoke-Control $window 'TomorrowButton'
    $absoluteHour.GetCurrentPattern([System.Windows.Automation.ValuePattern]::Pattern).SetValue('23')
    $absoluteMinute.GetCurrentPattern([System.Windows.Automation.ValuePattern]::Pattern).SetValue('58')
    Start-Sleep -Milliseconds 400
    if ($time.Current.Name -ne '23:58') {
        throw 'Tomorrow and clock input did not update the absolute preview.'
    }
    $datePicker.GetCurrentPattern([System.Windows.Automation.ExpandCollapsePattern]::Pattern).Expand()
    Start-Sleep -Milliseconds 400
    $calendarProcessCondition = New-Object System.Windows.Automation.PropertyCondition(
        [System.Windows.Automation.AutomationElement]::ProcessIdProperty, $appProcess.Id)
    $dayClassCondition = New-Object System.Windows.Automation.PropertyCondition(
        [System.Windows.Automation.AutomationElement]::ClassNameProperty, 'CalendarDayButton')
    $dayCondition = New-Object System.Windows.Automation.AndCondition(
        $calendarProcessCondition, $dayClassCondition)
    $calendarDays = [System.Windows.Automation.AutomationElement]::RootElement.FindAll(
        [System.Windows.Automation.TreeScope]::Descendants, $dayCondition)
    $selectedDay = $null
    foreach ($day in $calendarDays) {
        if ($day.Current.IsEnabled) { $selectedDay = $day; break }
    }
    if (-not $selectedDay) { throw 'No selectable calendar day was found.' }
    $selectedDay.GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke()
    Start-Sleep -Milliseconds 400
    Invoke-Control $window 'ActionButton'
    Start-Sleep -Milliseconds 500
    $state = Get-Content $statePath -Raw | ConvertFrom-Json
    if ([long]$state.dueUtcTicks -le 0) {
        throw 'The calendar-based absolute session did not start.'
    }
    Invoke-Control $window 'ActionButton'
    Start-Sleep -Milliseconds 400
    Invoke-Control $window 'DurationModeButton'
    Start-Sleep -Milliseconds 300
    if ($durationButton.Current.Name.IndexOf($check) -lt 0 -or
        $absoluteButton.Current.Name.IndexOf($check) -ge 0 -or
        $scheduleHint.Current.Name -eq $absoluteHint) {
        throw 'The duration schedule selection did not update its check mark and hint.'
    }
    Write-Output '[PASS] Schedule selection check marks and contextual hints.'
    Write-Output '[PASS] Calendar date, time input, past-time feedback, start and cancel.'
    Write-Output '[PASS] Main-window dry-run completed.'
    Close-App

    # CLI: auto-start in mini mode, add five minutes, expand, return and cancel.
    $arguments = '--dry-run --in 8s --start --mini --note night-backup'
    $appProcess = Start-Process -FilePath $exe -ArgumentList $arguments -PassThru
    $mini = Wait-Window $appProcess.Id 'MiniWindow'
    $miniTime = Find-ById $mini 'MiniTimeText'
    if (-not $miniTime) { throw 'Mini time display was not found.' }
    $beforeAdjustment = $miniTime.Current.Name
    Invoke-Control $mini 'MiniAdjustButton'
    Start-Sleep -Milliseconds 500
    $afterAdjustment = $miniTime.Current.Name
    if ($beforeAdjustment -eq $afterAdjustment) {
        throw 'The mini +5 button did not change the displayed countdown.'
    }
    Write-Output ('Mini adjustment: ' + $beforeAdjustment + ' -> ' + $afterAdjustment)
    Invoke-Control $mini 'MiniExpandButton'
    $window = Wait-Window $appProcess.Id 'MainWindow'
    if (-not (Find-ById $window 'AdjustButton')) {
        throw 'Expanding the mini window did not restore the running main window.'
    }
    Invoke-Control $window 'MiniButton'
    $mini = Wait-Window $appProcess.Id 'MiniWindow'
    Invoke-Control $mini 'MiniCancelButton'
    Start-Sleep -Milliseconds 500
    $state = Get-Content $statePath -Raw | ConvertFrom-Json
    if ([long]$state.dueUtcTicks -ne 0 -or -not $state.miniMode) {
        throw 'Mini cancellation did not clear the deadline and preserve mini mode.'
    }
    Invoke-Control $mini 'MiniExpandButton'
    $window = Wait-Window $appProcess.Id 'MainWindow'
    Write-Output '[PASS] CLI mini start, +5 minutes, expand, return and cancel.'
    Close-App

    # A second mini session verifies completion and automatic expansion.
    $appProcess = Start-Process -FilePath $exe -ArgumentList '--dry-run --in 3s --start --mini' -PassThru
    $mini = Wait-Window $appProcess.Id 'MiniWindow'
    Start-Sleep -Seconds 5
    $window = Wait-Window $appProcess.Id 'MainWindow'
    $status = Find-ById $window 'StatusText'
    if (-not $status -or $status.Current.Name -eq $initialStatus) {
        throw 'Mini dry-run completion did not return to the main window.'
    }
    Write-Output '[PASS] Mini dry-run completed and expanded; no power command was executed.'
}
finally {
    Close-App
    if ($null -ne $stateBackup) {
        [System.IO.File]::WriteAllBytes($statePath, $stateBackup)
    }
    elseif (Test-Path $statePath) {
        Remove-Item $statePath -Force
    }
}
