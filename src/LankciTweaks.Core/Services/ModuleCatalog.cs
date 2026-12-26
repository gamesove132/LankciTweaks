using LankciTweaks.Models;

namespace LankciTweaks.Services;

/// <summary>Single source of truth for what is and is not implemented.</summary>
public static class ModuleCatalog
{
    public static IReadOnlyList<ModuleInfo> All { get; } =
    [
        new("startmenu", "Start Menu", "Icon.Start",
            "A separate LankciTweaks launcher opened by your own shortcut. It does not replace the Windows Start Menu.",
            3, false,
            ["Configurable global shortcut", "Application search", "Pinned applications", "Recently used (launched from this menu)", "Layouts, colors and icons"],
            "ms-settings:personalization-start"),
        new("taskbar", "Taskbar", "Icon.Taskbar",
            "Icon alignment on Windows 11, with backup and restore.",
            2, true, [], "ms-settings:taskbar"),
        new("appearance", "Appearance", "Icon.Appearance",
            "Transparency and accent color placement. Theme mode and accent color are shown from Windows.",
            2, true, [], "ms-settings:personalization-colors"),
        new("themes", "Themes", "Icon.Themes",
            "Original LankciTweaks themes with an editor and import/export.",
            4, false,
            ["Lankci Dark, Lankci Light, Classic Desktop, Modern Glass", "Theme editor", "Import and export"],
            "ms-settings:themes"),
        new("backup", "Backup & Recovery", "Icon.Backup",
            "Original values, history and restore.",
            2, true, []),
        new("settings", "Settings", "Icon.Settings",
            "Application preferences.",
            5, false,
            ["Language", "Startup behavior", "Automatic updates", "Performance mode", "Logging", "Reset application settings"]),
    ];
}
