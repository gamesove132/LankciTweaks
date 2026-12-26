# LankciTweaks 0.2.0 (Phase 2)

Windows customization utility by Lankci for Windows 10 22H2 and Windows 11.

> **Test status:** logic tests pass outside Windows. The WPF application has **not** been built or run
> on Windows yet. Treat every Windows-facing feature as unverified until the checklist in
> `docs/PHASE2.md` passes on your machine.

## Features
- Taskbar icon alignment, left or center (Windows 11)
- Transparency effects on or off
- Accent color on Start/taskbar and on title bars
- Light/dark mode and colorization color display
- Backup before every change, per-setting restore, Restore All, history
- Compatibility check per setting; changes disabled on unknown builds

Nothing is changed at startup. No injection, no elevation, current user only.

## Build (Windows)
Install the .NET 10 SDK, then from this folder:

    powershell -ExecutionPolicy Bypass -File .\build.ps1

This runs the tests and publishes to `publish\`. Alternatively push the folder to GitHub:
`.github/workflows/build.yml` builds it on a Windows runner and uploads the result.

## Install and uninstall
Copy `publish\` anywhere and run `LankciTweaks.exe` (needs the .NET 10 Desktop Runtime).
To uninstall: use **Backup & Recovery → Restore All** first, then delete the program folder and
`%LOCALAPPDATA%\Lankci\LankciTweaks`. Deleting that data folder deletes your backups.

## Documentation
`docs/PHASE1.md`, `docs/PHASE2.md`, `CHANGELOG.md`
