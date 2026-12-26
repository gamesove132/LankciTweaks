using LankciTweaks.WindowsIntegration;

namespace LankciTweaks.Compatibility;

public sealed record SettingOption(int Value, string Label)
{
    public override string ToString() => Label; // read by screen readers
}

public sealed record SettingDefinition(
    string Id,
    string ModuleId,
    string Title,
    string Description,
    string Key,
    string ValueName,
    int DefaultValue,
    IReadOnlyList<SettingOption> Options,
    bool OnWindows10,
    bool OnWindows11,
    string ApplyNote,
    ChangeArea Area)
{
    public string Label(int value) =>
        Options.FirstOrDefault(o => o.Value == value)?.Label ?? $"Other ({value})";

    public string RegistryPath => $@"HKCU\{Key} → {ValueName} (DWORD)";
}

/// <summary>
/// The only registry values LankciTweaks may write. Backups refer to these by id,
/// so an edited backup file cannot redirect a restore to another key.
/// </summary>
public static class SettingCatalog
{
    private const string Advanced = @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced";
    private const string Personalize = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";
    private const string Dwm = @"Software\Microsoft\Windows\DWM";

    private static readonly SettingOption[] OnOff = [new(1, "On"), new(0, "Off")];

    public const string TaskbarAlignment = "taskbar.alignment";
    public const string Transparency = "appearance.transparency";
    public const string AccentOnStart = "appearance.accentStartTaskbar";
    public const string AccentOnTitleBars = "appearance.accentTitleBars";

    public static IReadOnlyList<SettingDefinition> All { get; } =
    [
        new(TaskbarAlignment, "taskbar", "Taskbar icon alignment",
            "Where Start and the taskbar icons sit. If your build lets you dock the taskbar on a side, Left means Top.",
            Advanced, "TaskbarAl", 1, [new(0, "Left"), new(1, "Center")], false, true,
            "Usually applies at once. If it does not, restart Windows Explorer from Task Manager, or sign out and in.",
            ChangeArea.Taskbar),
        new(Transparency, "appearance", "Transparency effects",
            "The Windows-wide transparency switch for Start, the taskbar and other surfaces.",
            Personalize, "EnableTransparency", 1, OnOff, true, true,
            "Usually applies at once. Some open windows update only after they are reopened.",
            ChangeArea.Appearance),
        new(AccentOnStart, "appearance", "Accent color on Start and taskbar",
            "Visible only while the Windows mode is Dark.",
            Personalize, "ColorPrevalence", 0, OnOff, true, true,
            "If nothing changes, restart Windows Explorer from Task Manager, or sign out and in.",
            ChangeArea.Appearance),
        new(AccentOnTitleBars, "appearance", "Accent color on title bars and borders",
            "Applies to windows that use the standard Windows frame.",
            Dwm, "ColorPrevalence", 0, OnOff, true, true,
            "May need sign-out and sign-in.",
            ChangeArea.Appearance),
    ];

    public static SettingDefinition? Find(string id) => All.FirstOrDefault(s => s.Id == id);
}
