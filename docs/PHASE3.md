# Phase 3: LankciTweaks Start menu

A separate window. The Windows Start menu is not disabled or modified; its button keeps working.

## Features
- Apps from the Windows Applications folder (desktop and Store apps), with a shortcut-scan fallback.
- Search, alphabetical "All apps", pin/unpin (right-click or the Menu key), 4 recent items.
  "Recent" means launched from this menu only.
- User name (opens account settings; the account picture is not shown), lock, sleep, sign out,
  restart, shut down. The last three ask for confirmation.
- Size, corner radius, color, opacity, animation time, icon size, pin limit, dark/light/system theme.
- Rounded corners, fade and slide. No acrylic blur.

## Opening it
- Button on the Start Menu page, or the tray icon.
- Global shortcut via `RegisterHotKey` (off by default; Alt+Shift+Space when enabled).
- Windows key alone (off by default) via a low-level keyboard hook in the LankciTweaks process.
  It sends an unassigned key (0xE8) so the native menu stays closed. Win+E and similar still work.
  It does not work while an elevated program has focus. Exiting LankciTweaks removes it.
- LankciTweaks must be running. It does not start with Windows; to do that, put a shortcut in `shell:startup`.

## Limits
Primary monitor only. No folders, live tiles, file search, or reordering of pins.

## Test on Windows
1. Apps and icons appear, including a Store app; each launches.
2. Search, arrows, Tab, Enter, Esc, click outside, Apps key.
3. Pin, restart LankciTweaks, pin is kept.
4. Hotkey; then Windows key, Win+E, Win+L and press Win again; exit and check the native menu.
5. 100%, 150% scaling; light and dark themes.
6. Each power button (save your work first).
