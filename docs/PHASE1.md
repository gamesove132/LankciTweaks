# Phase 1

> Describes the shell delivered in 0.1.0. Phase 2 (`PHASE2.md`) adds registry writes, so statements
> that the app does not modify Windows apply to 0.1.0 only.

## How it works
- **Version detection:** family and support level come from the build number (`Environment.OSVersion`).
  The registry `ProductName` is not used because it says "Windows 10" on Windows 11.
  Edition, display version and revision are read from `HKLM\...\Windows NT\CurrentVersion`.
- **Supported builds:** Windows 10 19045; Windows 11 22000, 22621, 22631, 26100, 26200, 26300, 28000.
  "Supported" means the app recognises the build, not that Microsoft still services it.
  Newer builds are "Untested"; later modules must keep modifications disabled there.
  Server editions and older Windows 10 builds are "Unsupported".
- **Theme:** read from `HKCU\...\Themes\Personalize`; refreshed by the system preference event, no polling.
- **MVVM:** view models are in the Core project; pages are created the first time they are opened.
- **Privacy:** the log stays local, replaces the user name and profile path, and omits exception messages.

## Limitations
- Microsoft Learn lists the personalization values as a reference for reading settings; this is not a
  supported write API. Missing values show "Unknown".
- Under x64 emulation on ARM64, check the reported architecture before relying on it.
- UI text is English only until Phase 5.

## Later phases
Taskbar and appearance decisions are recorded in `PHASE2.md`. The Start Menu (Phase 3) will be a
separate launcher; `RegisterHotKey` cannot take over the Windows key on its own.

## Manual test checklist (run on both Windows 10 22H2 and Windows 11)
1. Dashboard shows the same build as `winver`, the right architecture and edition.
2. Switch light/dark mode in Windows Settings: the theme card updates.
3. Open every sidebar page, using mouse and keyboard.
4. Narrow the window below 820 px: the sidebar collapses to icons.
5. Each Windows Settings shortcut opens the expected page.
6. Close on a page, reopen: size and page are restored.
7. Put invalid text in `settings.json`: the app starts with defaults and keeps `settings.json.bad`.
8. Start a second copy: it reports that the app is already running.
9. Turn off Windows animation effects: page fade stops.
10. Note memory use in Task Manager on the low-end PC.
