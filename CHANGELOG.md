# Changelog

## 0.2.0 - Phase 2 (2026-12-26)

### Added
- Taskbar page: left/center alignment for Windows 11, with preview and confirmation.
- Appearance page: transparency, accent color on Start/taskbar and title bars, light/dark mode and
  colorization color display.
- Backup & Recovery page: saved originals, status (original, changed by app, changed outside,
  missing, unreadable), per-setting restore, Restore All, replace-backup, history.
- `SettingChangeService`: the single write path, with write-ahead backup, read-back check and rollback.
- Setting allowlist and compatibility service, checked per setting.
- `UserRegistry` (HKCU only), `SystemNotifier`, `AccentColorProvider`.
- Themed confirmation dialog (Cancel is the default) and success/error banner.
- Dashboard: live module status, active change count, compatibility list.
- Tests for backup, restore, rollback, permissions, damaged files, compatibility and confirmation,
  plus a Windows-only registry test.
- GitHub Actions workflow for building on Windows; `docs/PHASE2.md`; this changelog.

### Changed
- Pages refresh when opened, when the window is activated and when Windows preferences change.
- Modules list includes Appearance; Taskbar and Backup are marked available.
- Version 0.2.0.

### Fixed (found in Phase 1)
- Module status and active count on the Dashboard were fixed values.
- Only the Dashboard reacted to Windows theme changes.
- The Phase 1 reader reports a permission error as a missing value. It is still used for detection,
  but backups and writes use a reader that reports the error.

### Not done
- WPF build and on-device testing on Windows.
- Setting the accent color or theme mode; custom taskbar styling (no supported API).
