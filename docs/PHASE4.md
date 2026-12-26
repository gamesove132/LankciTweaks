# Phase 4: taskbar customization and profiles

## Alignment
| | Windows 10 | Windows 11 |
|---|---|---|
| Left / center | Experimental centering of app icons | Native `TaskbarAl` setting |
| Right | Not supported | Not supported |
| System Start button moved | No | Yes, with center |

## Registry settings (HKCU, backed up, confirmed)
| Setting | Value | Data | Builds |
|---|---|---|---|
| Alignment | Explorer\Advanced\TaskbarAl | 0, 1 | Windows 11 |
| Icon size | Explorer\Advanced\TaskbarSmallIcons | 0, 1 | Windows 10 |
| Combine buttons | Explorer\Advanced\TaskbarGlomLevel | 0, 1, 2 | Windows 10 |
| Search | Search\SearchboxTaskbarMode | 0, 1, 2 | Windows 10 |
| Task View button | Explorer\Advanced\ShowTaskViewButton | 0, 1 | both |
| App / Windows mode | Themes\Personalize\AppsUseLightTheme, SystemUsesLightTheme | 0, 1 | both |

Paths are under `Software\Microsoft\Windows\CurrentVersion`. None is a supported write API, and
none of the new values has been verified on a PC by this project. Windows may ignore or reset one.

## Experimental effects (Windows 10 19045 only, off by default)
- **Centering:** moves the `MSTaskListWClass` window inside the taskbar; sizes come from UI Automation.
  Spacing is whatever Windows uses, so it stays equal. Rechecked every 0.7 s while enabled.
- **Own button:** a LankciTweaks window drawn over the space beside the icons. It is not the system
  Start button, which stays on the left.
- **Background:** transparent, blurred or colored via `SetWindowCompositionAttribute`.
- No injection or memory access. All of it is undocumented and can break with a Windows update.
- Turned off, or on normal exit, the taskbar is restored. After a crash or forced close, restart
  Windows Explorer from Task Manager.
- Applied at startup only if that box is ticked.
- Primary taskbar, horizontal only, for centering and the button.

## Not supported
Icon spacing, taskbar position, rounded taskbar, Windows 11 background effects.

## Profiles
Windows 11 Style, Windows 10 Classic, Minimal (read only) and Custom, plus your own.
Save current settings, apply, export, import, delete/reset. Import accepts only known settings and
values (64 KB limit) and never enables apply-at-startup. Incompatible settings are skipped. On Windows 11
effects are ignored. A profile does not revert settings it does not list: use Restore All.

## Test on Windows
1. Windows 10: center; open and close several apps; change scaling; try small icons.
2. Full-screen video or game: the own button hides. Auto-hide taskbar too.
3. Each background style, then Standard, then exit: taskbar is normal.
4. Restart Explorer while effects are on: they come back within a second or two.
5. Apply each profile, then Restore All.
6. Windows 11: alignment left/center; effects disabled with an explanation.
