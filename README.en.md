<div align="center">
  <img src="assets/DimTide.png" width="112" alt="DimTide logo">

  # DimTide

  **Leave the night to time.**

  A tiny, calm countdown hibernation and shutdown app for Windows, drawn as a fading tidal ring.

  [![Windows](https://img.shields.io/badge/Windows-10%20%7C%2011-0078D4?logo=windows&logoColor=white)](../../releases/latest)
  [![Size](https://img.shields.io/badge/EXE-100%20KB-A6EFCF)](../../releases/latest)
  [![License](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)

  **[Download](../../releases/latest)** · [简体中文](README.md) · [Contributing](CONTRIBUTING.md)

  <img src="assets/preview.png" width="450" alt="DimTide dark interface and countdown ring">
  <br><br>
  <img src="assets/mini-preview.png" width="366" alt="DimTide floating mini countdown with note and controls">
</div>

[View the expanded calendar interface](assets/calendar-preview.png)

## Why DimTide?

DimTide replaces the usual timer grid with a quiet, fading tidal ring. The light falls with the remaining time, then turns warm during the final minute—when cancelling should be effortless.

- **Tiny and native**: approximately 100 KB, one EXE, no browser runtime, ads, analytics, or network requests.
- **Nothing to install**: uses the WPF / .NET Framework 4.x components included with Windows.
- **Easy to cancel**: final-minute warning, `Esc` shortcut, and tray controls.
- **Respectful shutdown**: no `/f` switch to force-close other applications.
- **Recoverable**: an unfinished deadline can be restored after an unexpected process exit; expired sessions are never executed retroactively.

## Features

- Countdown to **hibernate** or **shut down**, with in-flight mode switching.
- Duration or absolute-time scheduling with **today/tomorrow shortcuts and a dark-themed calendar date picker**, up to seven days.
- Separate hour/minute fields, 24-hour guidance, and specific feedback for past or invalid times.
- A **244×76 floating mini window** with a tidal ring, countdown, note, and essential controls.
- An optional intention note shared by the main window, mini window, and tray tooltip.
- Command-line scheduling and automatic mini-mode startup.
- Mouse wheel adjusts five minutes; `Shift + wheel` adjusts one minute.
- Add five minutes while running in either window.
- Tray mode, always-on-top option, and single-instance activation.
- Colour change, taskbar flashing, system sound, and tray notification in the last 60 seconds.
- Local state only, including the mini-window position; no telemetry.
- A full `--dry-run` mode that never invokes a power command.

## Download and run

Get `DimTide.exe` or the ZIP package from **[Releases](../../releases/latest)**, then double-click the executable. Administrator rights are not required.

DimTide targets 32-bit and 64-bit Windows 10 / 11. It has been built and UI-tested on Windows 10 Enterprise LTSC 2021.

Hibernation must be enabled by Windows. If it is unavailable, DimTide shows an error and suggests `powercfg /hibernate on`; it never changes that setting automatically.

**Save your work before scheduling a shutdown.** DimTide does not force-close applications, but Windows and individual applications still follow their normal shutdown behaviour.

## Controls

| Action | Control |
| --- | --- |
| Start or cancel | `Ctrl + Enter` |
| Cancel | `Esc` |
| Adjust by five minutes | Mouse wheel over the ring |
| Adjust by one minute | `Shift + mouse wheel` |
| Always on top | `◎` in the title bar |
| Enter / expand mini mode | `▱` or double-click the ring / `↗` in the mini window |
| Mini adjust / cancel | `＋5` / `×`, or `Esc` to cancel |
| Exit and cancel | Tray icon context menu |

### Safe demo

```powershell
.\DimTide.exe --dry-run
```

The interface displays a demo badge. No power command is started when the countdown finishes.

### Command line and mini mode

```powershell
# Hibernate in 45 minutes, start immediately, and float on the desktop
.\DimTide.exe --hibernate --in 45m --mini --start

# Shut down at 23:30; a time already passed means tomorrow
.\DimTide.exe --shutdown --at 23:30 --start

# Ten-second safe demo with an intention note
.\DimTide.exe --dry-run --in 10s --start --note "Night backup"
```

`--in` accepts `90s`, `1.5h`, `45m`, or `1d`. `--at` accepts `HH:mm`, `tomorrow HH:mm` (Chinese UI: `明天 HH:mm`), or `yyyy-MM-dd HH:mm`. Use `--mini` for the floating window and `--start` to begin immediately. Always include `--dry-run` in automation. Run `--help` for complete usage.

## Build from source

You only need Windows PowerShell and the .NET Framework compiler included with Windows—no Visual Studio, .NET SDK, or NuGet packages:

```powershell
cd DimTide
powershell.exe -NoProfile -File .\build.ps1 -Test
```

The executable is written to `bin/DimTide.exe`. Twenty-four unit tests cover deadline arithmetic, rounding, progress bounds, adjustment limits, restoration, power-command arguments, time parsing, calendar selection, CLI validation, and multi-monitor mini-window placement.

A UI Automation smoke test is also available:

```powershell
powershell.exe -NoProfile -File .\tools\Test-DryRunUi.ps1
```

It covers the main countdown, calendar expansion, date/time input, past-time feedback, CLI auto-start, mini-window adjustment, expansion, cancellation, and completion. Every launch uses `--dry-run`; the previous local settings are restored afterwards.

## Privacy and security

DimTide makes no network requests and stores state only in `%LOCALAPPDATA%\DimTide\state.json`. It runs without elevation. The only power-command entry point is `PowerService`, which invokes the fixed system `shutdown.exe` path with `/h` or `/s /t 0`.

Releases include SHA-256 checksums. Please see [SECURITY.md](SECURITY.md) for responsible disclosure.

## Contributing

Bug reports, ideas, translations, and pull requests are welcome. Read [CONTRIBUTING.md](CONTRIBUTING.md) and open an issue before major design changes.

## License

[MIT License](LICENSE) © 2026 DimTide contributors
