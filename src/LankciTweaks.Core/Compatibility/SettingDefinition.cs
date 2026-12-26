using LankciTweaks.WindowsIntegration;
using static LankciTweaks.Localization.Loc;

namespace LankciTweaks.Compatibility;

public sealed record SettingOption(int Value, string Label)
{
    public override string ToString() => Label; // read by screen readers
}

public sealed record SettingDefinition(
    string Id, string ModuleId, string Key, string ValueName, int DefaultValue,
    string OptionSet, int[] Values, bool OnWindows10, bool OnWindows11, ChangeArea Area)
{
    public string Title => T("set." + Id);
    public string Description => T($"set.{Id}.d");
    public string ApplyNote => T("note.restart");
    public IReadOnlyList<SettingOption> Options => Values.Select(v => new SettingOption(v, Label(v))).ToList();
    public string Label(int value) => Values.Contains(value) ? T($"opt.{OptionSet}.{value}") : $"{value}";
    public string RegistryPath => $@"HKCU\{Key} → {ValueName} (DWORD)";
}

/// <summary>
/// The only registry values LankciTweaks may write. Backups and profiles refer to these by id,
/// so an edited file cannot redirect a write to another key.
/// </summary>
public static class SettingCatalog
{
    private const string Advanced = @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced";
    private const string Personalize = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";
    private const string Search = @"Software\Microsoft\Windows\CurrentVersion\Search";
    private const string Dwm = @"Software\Microsoft\Windows\DWM";

    public const string TaskbarAlignment = "taskbar.alignment";
    public const string SmallIcons = "taskbar.smallIcons";
    public const string Combine = "taskbar.combine";
    public const string SearchBox = "taskbar.search";
    public const string TaskView = "taskbar.taskView";
    public const string Transparency = "appearance.transparency";
    public const string AccentOnStart = "appearance.accentStartTaskbar";
    public const string AccentOnTitleBars = "appearance.accentTitleBars";
    public const string AppTheme = "appearance.appTheme";
    public const string SystemTheme = "appearance.systemTheme";

    public static IReadOnlyList<SettingDefinition> All { get; } =
    [
        new(TaskbarAlignment, "taskbar", Advanced, "TaskbarAl", 1, "align", [0, 1], false, true, ChangeArea.Taskbar),
        new(SmallIcons, "taskbar", Advanced, "TaskbarSmallIcons", 0, "small", [0, 1], true, false, ChangeArea.Taskbar),
        new(Combine, "taskbar", Advanced, "TaskbarGlomLevel", 0, "glom", [0, 1, 2], true, false, ChangeArea.Taskbar),
        new(SearchBox, "taskbar", Search, "SearchboxTaskbarMode", 2, "search", [0, 1, 2], true, false, ChangeArea.Taskbar),
        new(TaskView, "taskbar", Advanced, "ShowTaskViewButton", 1, "onoff", [1, 0], true, true, ChangeArea.Taskbar),
        new(Transparency, "appearance", Personalize, "EnableTransparency", 1, "onoff", [1, 0], true, true, ChangeArea.Appearance),
        new(AppTheme, "appearance", Personalize, "AppsUseLightTheme", 1, "theme", [0, 1], true, true, ChangeArea.Appearance),
        new(SystemTheme, "appearance", Personalize, "SystemUsesLightTheme", 1, "theme", [0, 1], true, true, ChangeArea.Appearance),
        new(AccentOnStart, "appearance", Personalize, "ColorPrevalence", 0, "onoff", [1, 0], true, true, ChangeArea.Appearance),
        new(AccentOnTitleBars, "appearance", Dwm, "ColorPrevalence", 0, "onoff", [1, 0], true, true, ChangeArea.Appearance),
    ];

    public static SettingDefinition? Find(string id) => All.FirstOrDefault(s => s.Id == id);
}
