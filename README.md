<p align="center">
  <img src="assets/icon.png" width="96" alt="">
</p>

<h1 align="center">VolumeWheel</h1>

<p align="center">
  Hold a mouse button or a key and turn the wheel to change the Windows volume.<br>
  The tray icon always shows the current level.
</p>

<p align="center">
  <a href="https://github.com/BinaryRulez/VolumeWheel/actions/workflows/build.yml"><img src="https://github.com/BinaryRulez/VolumeWheel/actions/workflows/build.yml/badge.svg" alt="Build"></a>
  <a href="https://github.com/BinaryRulez/VolumeWheel/releases/latest"><img src="https://img.shields.io/github/v/release/BinaryRulez/VolumeWheel" alt="Latest release"></a>
  <a href="LICENSE"><img src="https://img.shields.io/github/license/BinaryRulez/VolumeWheel" alt="MIT license"></a>
</p>

---

## Features

- **Hold + wheel = volume.** By default, hold the right mouse button and turn the wheel. You can choose the right, left or middle button, **Alt** or **Shift** instead. (Ctrl is deliberately not offered: almost every app uses it to zoom.)
- **Clicks keep working.** A plain click or a drag with the chosen button behaves as usual. After a volume change, releasing the button does not click or open a context menu.
- **Volume in the tray.** The icon shows the volume percentage in gold on black, grey when muted. It also follows changes made with the volume keys or the Windows mixer.
- **Adjustable step.** From 1 to 10 points per wheel notch (default 2). Raising the volume unmutes.
- **English and French.** Follows the Windows display language by default. You can change it from the menu.
- **Lightweight.** A single exe of about 100 KB. Uses .NET Framework 4.8, which is already part of Windows 10 and 11. No console window and no taskbar button.

All options are in the tray icon menu (right-click the icon):

| Menu | What it does |
| --- | --- |
| **Pause shortcut** | Turns the shortcut off until you click it again (for games, for example). The icon is dimmed with a red bar while paused. Not kept after a restart |
| **Hold: …** | The button or key to hold while turning the wheel |
| **Volume step: …** | How much the volume changes per wheel notch (1 to 10) |
| **Language** | System default, English or Français |
| **Check for updates** | If there is a newer release, click the notification to install it |
| **Install update x.y.z** | The same, later. Only there when an update has been found |
| **Project page** | Opens this page |
| **Uninstall…** | Removes VolumeWheel completely |
| **Quit** | Closes VolumeWheel. It will not start with your next session until you start it again |

## Install

Requires Windows 10 (version 1903 or later) or Windows 11. No admin rights needed.

**Option 1: one command.** Open PowerShell and run:

```powershell
irm https://raw.githubusercontent.com/BinaryRulez/VolumeWheel/main/install.ps1 | iex
```

**Option 2: download.** Get `VolumeWheel.exe` from the [latest release](https://github.com/BinaryRulez/VolumeWheel/releases/latest) and double-click it.

Either way, VolumeWheel:

- installs itself in `%LOCALAPPDATA%\Programs\VolumeWheel`,
- adds a Start menu shortcut and an entry in **Settings > Apps > Installed apps**,
- starts now and every time you sign in.

> **Windows SmartScreen.** The exe is not code-signed, so Windows may say it "protected your PC" when you double-click a downloaded copy. Click **More info**, then **Run anyway**. The one-line command does not trigger this warning. Every release is built from this repository by GitHub Actions, and `SHA256SUMS.txt` lists the checksums of its files.

## Update

Use any of these:

- tray menu > **Check for updates**, then click the notification, or later **Install update x.y.z**
- run the install command again,
- download and double-click a newer `VolumeWheel.exe`.

The running copy closes, the new version replaces it, and your settings are kept.

## Uninstall

Use any of these:

- tray menu > **Uninstall…**
- **Settings > Apps > Installed apps** > VolumeWheel > **Uninstall**
- from PowerShell: `& "$env:LOCALAPPDATA\Programs\VolumeWheel\VolumeWheel.exe" --uninstall`

This removes the program, its shortcut, its settings and its automatic start.

## Good to know

- **Mouse-button triggers delay the press slightly.** VolumeWheel waits to see whether you turn the wheel, move the mouse or release the button before passing the press on. On the desktop you will not notice it. In games that use a held button (for example right-click to aim), choose **Alt** or **Shift**, or quit VolumeWheel while playing.
- **With Shift,** Shift + wheel no longer scrolls horizontally.
- **Windows running as administrator** (Task Manager, for example) do not let a normal app see the mouse. Hold + wheel does nothing over them, and the button works normally there.
- **Network.** VolumeWheel only goes online when you choose *Check for updates* or *Install update*. It then asks the GitHub API for the latest release.

### Command line

| Switch | Effect |
| --- | --- |
| `--install` | Install or update (the default when the exe runs from outside its install folder) |
| `--uninstall` | Uninstall |
| `--silent` | No dialogs; the result is in the exit code (0 = OK, 1 = error, 2 = another copy could not be closed) |
| `--no-launch` | With `--install`: do not start the app afterwards |

## Build from source

Install the [.NET SDK](https://dotnet.microsoft.com/download) 8 or later, then:

```powershell
dotnet build VolumeWheel.sln -c Release
dotnet test VolumeWheel.sln -c Release
```

The exe is created in `src/VolumeWheel/bin/Release/net48/`.

### Project layout

```
src/VolumeWheel/
  Program.cs                  entry point: install, uninstall or run the tray app
  Input/VolumeHook.cs         low-level mouse hook (hold + wheel, click/drag replay)
  Audio/                      Windows Core Audio: read and change the master volume
  Tray/TrayApplicationContext.cs   tray icon, menu, settings changes
  Tray/TrayIconRenderer.cs    draws the percentage icon
  Setup/Installer.cs          per-user install, autostart, Installed apps entry, uninstall
  Setup/Updater.cs            GitHub releases: check, download, verify
  Setup/SingleInstance.cs     single instance; asks the running copy to close or to show itself
  Settings.cs                 settings in HKCU\Software\VolumeWheel
  Texts.cs                    English and French strings
tests/VolumeWheel.Tests/      unit tests (xUnit)
build/smoke-test.ps1          CI: real install, start and uninstall on Windows
build/package.ps1             CI: release files and checksums
install.ps1                   one-line installer
```

### Releasing a new version

1. Change `<Version>` in `Directory.Build.props`.
2. Add a `## [x.y.z]` section to `CHANGELOG.md`.
3. Push to `main`.

GitHub Actions builds, tests, runs the install/uninstall smoke test and publishes the release (`VolumeWheel.exe`, `VolumeWheel-x.y.z.exe`, `SHA256SUMS.txt`). It then checks the one-line install against the new release.

## License

[MIT](LICENSE) © BinaryRulez
