using LankciTweaks.Models;

namespace LankciTweaks.Services;

/// <summary>Single source of truth for what is and is not implemented.</summary>
public static class ModuleCatalog
{
    public static IReadOnlyList<ModuleInfo> All { get; } =
    [
        new("startmenu", "Start Menu", "Icon.Start", "", 3, true, [], "ms-settings:personalization-start"),
        new("taskbar", "Taskbar", "Icon.Taskbar", "", 4, true, [], "ms-settings:taskbar"),
        new("appearance", "Appearance", "Icon.Appearance", "", 2, true, [], "ms-settings:personalization-colors"),
        new("themes", "Themes", "Icon.Themes", "", 4, true, [], "ms-settings:themes"),
        new("backup", "Backup & Recovery", "Icon.Backup", "", 2, true, []),
        new("settings", "Settings", "Icon.Settings", "", 5, true, []),
    ];
}
