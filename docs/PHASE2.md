# Phase 2: customization engine

## Flow of a change
1. Check compatibility and that the value is allowed.
2. Read the current value. A permission error or unexpected type stops here.
3. Save the original to `backups.json` (first change only). If saving fails, nothing is written.
4. Write the DWORD, then read it back. If it differs, put the previous value back.
5. Record history and broadcast `WM_SETTINGCHANGE`.

## Registry values written (all HKCU)
None of these is a supported write API. Microsoft Learn lists the personalization values as a
reference for reading settings:
https://learn.microsoft.com/en-us/windows/apps/develop/settings/settings-common

| Setting | Key under HKCU\Software\Microsoft\Windows | Value | Data | Default if absent |
|---|---|---|---|---|
| Taskbar alignment | CurrentVersion\Explorer\Advanced | TaskbarAl | 0 left, 1 center | 1 |
| Transparency | CurrentVersion\Themes\Personalize | EnableTransparency | 0/1 | 1 |
| Accent on Start and taskbar | CurrentVersion\Themes\Personalize | ColorPrevalence | 0/1 | 0 |
| Accent on title bars | DWM | ColorPrevalence | 0/1 | 0 |

Notes:
- `TaskbarAl`: Microsoft's Windows 11 reference page lists alignment in a different form
  (`SystemSettings_DesktopTaskbar_Al`). The DWORD used here is the one community guides report.
- The read reference spells the Personalize value `ColorPrevalance`. This app uses `ColorPrevalence`,
  the usual name. Checklist item 6 confirms it on a real PC.
- Theme mode (`AppsUseLightTheme`, `SystemUsesLightTheme`) is read only.
- The accent color is read with `DwmGetColorizationColor` and can differ from the swatch in Settings.
  It is not changed: choose it in Windows Settings.
- Custom taskbar colors, transparency levels and rounded corners are not implemented (no supported API).

## Compatibility table
| Build | Alignment | Transparency / accent placement |
|---|---|---|
| 19045 (Windows 10 22H2) | Unsupported | Allowed |
| 22000, 22621, 22631, 26100, 26200, 26300, 28000 | Allowed | Allowed |
| Other Windows 11 builds | Untested: apply disabled | Untested: apply disabled |
| Server, other Windows 10 builds | Unsupported | Unsupported |

"Allowed" means the app permits the change. It does **not** mean it was tested on that build;
none has been tested yet. Restore stays available on untested builds so you can always go back.

## Backups
- Location: `%LOCALAPPDATA%\Lankci\LankciTweaks\backups.json`, previous copy in `backups.json.bak`.
- Each entry: setting id, whether the value existed, original and applied data, timestamps, Windows
  version, build, edition and architecture. Restore can only target the four values above.
- The original is replaced only through "Keep current as original" and a confirmation.
- If the value did not exist before, restore deletes it (a key the app had to create is left empty).
- If the file is damaged or missing while `.bak` exists, changes are disabled. To recover: close the
  app, keep copies of both files, then rename `backups.json.bak` to `backups.json`. The `.bak` is one
  save older, so compare the listed values before restoring.

## Manual test checklist (not yet performed)
Run on Windows 10 22H2 and on Windows 11. Export the two registry keys first, or use a VM.
1. `build.ps1` finishes; all tests pass (includes a real-registry test on a throwaway key).
2. Start the app: no registry value changes and no backup file appears.
3. Every page opens with no binding errors; the mouse wheel scrolls over the choice buttons.
4. Cancel a confirmation (also with Enter and Esc): nothing changes.
5. Windows 11: apply Left, then Center. Note whether Explorer must be restarted.
6. Toggle each appearance setting and compare with Windows Settings and the screen.
7. Restore one setting, then Restore All. Compare with the exported keys.
8. Change a setting in Windows Settings: the app shows it on return, as "Changed outside".
9. Windows 10: alignment is disabled with an explanation.
10. Replace `backups.json` with invalid text: Apply and Restore are refused.
