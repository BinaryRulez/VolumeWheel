# Changelog

All notable changes to VolumeWheel are documented here.
The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the project uses [Semantic Versioning](https://semver.org/).

**Releasing:** bump `<Version>` in `Directory.Build.props` and add a matching `## [x.y.z]` section below.
When this reaches `main`, GitHub Actions builds, tests and publishes the release with this section as its notes.

## [1.2.0] - 2026-12-27

### Changed
- Updates work the same way as in the other BinaryRulez apps. When one is found, click the notification to install it.
- Too late to click? *Install update x.y.z* stays in the right-click menu, next to *Check for updates*.
- If the update has been withdrawn in the meantime, a message says so and the menu entry goes away.

## [1.1.1] - 2026-12-13

### Fixed
- Clicking a tray menu option (pause, key to hold, step, language) no longer crashes with "Collection was modified". The menu is now rebuilt safely after each change.

## [1.1.0] - 2026-12-13

### Added
- **Pause shortcut** in the tray menu. While it is checked, VolumeWheel stops watching the mouse: clicks, drags and the wheel reach applications exactly as if it were not running (handy in games). Click it again to resume. The icon is dimmed with a red bar and the tooltip says so while paused.
- The pause is not remembered: VolumeWheel always starts with the shortcut active.

## [1.0.1] - 2026-12-06

### Fixed
- Installing or updating while an old PowerShell version of VolumeWheel is running now closes that script automatically, instead of asking you to quit it by hand.
- The one-line installer shows short, readable messages instead of PowerShell error blocks.

## [1.0.0] - 2026-12-06

First release as a compiled application. It replaces the earlier `VolumeWheel.bat` + PowerShell scripts and keeps all their features.

### Features
- Hold a key and turn the mouse wheel to change the Windows volume. The key can be the right, left or middle mouse button, Alt or Shift (Ctrl is left out on purpose: it is used for zooming almost everywhere).
- Plain clicks and drags still work with the chosen mouse button. After a volume change, releasing the button does not click or open a context menu. Releasing Alt does not activate the window menu bar.
- Tray icon showing the current volume in gold on black (grey when muted). It follows changes made elsewhere (volume keys, Windows mixer…).
- Volume step from 1 to 10 points per wheel notch (default 2). Raising the volume unmutes.
- English and French interface. Follows the Windows language by default and can be changed from the tray menu.
- Settings kept between sessions (and taken over from the PowerShell versions).

### Installation and updates
- A single `VolumeWheel.exe`: double-click it to install for the current user, no admin rights needed.
- Starts with the session, appears in *Installed apps*, uninstalls cleanly (program, shortcut, settings, autostart).
- **Quit** closes the app and stops it from starting with the next session. Starting it again turns this back on.
- One-line install and update: `irm https://raw.githubusercontent.com/BinaryRulez/VolumeWheel/main/install.ps1 | iex`.
- **Check for updates…** in the tray menu downloads the latest release, verifies its SHA-256 checksum and installs it.
- No console window, no taskbar button.

## Before 1.0.0 — PowerShell prototypes

These versions were a `.bat` file starting a PowerShell script. They are superseded by 1.0.0.

- **Script 1.2**: PowerShell started through `conhost --headless`, so no terminal shows in the taskbar.
- **Script 1.1**: choice of the key to hold (right, left or middle button, Alt, Shift); version in the file names.
- **Script 1.0**: right button + wheel changes the volume; tray icon with the percentage; adjustable step; autostart removed by *Quit*.
