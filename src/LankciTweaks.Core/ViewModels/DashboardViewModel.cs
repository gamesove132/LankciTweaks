using LankciTweaks.Backup;
using LankciTweaks.Compatibility;
using LankciTweaks.Core;
using LankciTweaks.Models;
using LankciTweaks.Services;
using LankciTweaks.WindowsIntegration;
using static LankciTweaks.Localization.Loc;

namespace LankciTweaks.ViewModels;

public sealed record ModuleStatus(string Id, string Title, string StatusText);

public sealed class DashboardViewModel : ObservableObject, IRefreshable
{
    private readonly IThemeDetectionService _themes;
    private readonly ISettingsLauncher _launcher;
    private readonly SettingChangeService _changes;
    private ThemeInfo _theme;
    private BackupOverview _backups;
    private string _message = "";

    public DashboardViewModel(
        IWindowsVersionService versions,
        IThemeDetectionService themes,
        ISettingsLauncher launcher,
        SettingChangeService changes,
        string appVersion,
        Action<string> navigate)
    {
        _themes = themes;
        _launcher = launcher;
        _changes = changes;
        _backups = changes.GetBackups();
        Windows = versions.Detect();
        _theme = themes.Detect();
        AppVersion = appVersion;
        NavigateCommand = new RelayCommand(p => { if (p is string id) navigate(id); });
        OpenWindowsSettingsCommand = new RelayCommand(p => Open(p as string));
        RefreshCommand = new RelayCommand(_ => Refresh());
    }

    public string Title => T("nav.dashboard");
    public WindowsInfo Windows { get; }
    public string AppVersion { get; }
    public string UpdateStatus => T("dash.updates");
    public string BuildLine => T("dash.build", Windows.BuildText);
    public string EditionLine => T("dash.edition", Windows.Edition);
    public string VersionLine => T("dash.version", AppVersion);
    public IReadOnlyList<ModuleStatus> Modules =>
        ModuleCatalog.All.Select(m => new ModuleStatus(m.Id, T("nav." + m.Id), Status(m))).ToList();

    public int ActiveModuleCount => _backups.Items.Where(IsActive).Select(i => i.Definition.ModuleId).Distinct().Count();

    public string ActiveModulesText => _backups.Error
        ?? (ActiveModuleCount == 0 ? T("dash.noChanges") : T("dash.changes", _backups.Items.Count(IsActive)));

    public IReadOnlyList<string> CompatibilityRows =>
    [
        .. SettingCatalog.All.Select(s => $"{s.Title}: {CompatibilityService.Evaluate(s, Windows).Reason}"),
        $"{T("dash.effects")}: {CompatibilityService.TaskbarEffects(Windows).Reason}"
    ];

    private static bool IsActive(BackupItem item) =>
        item.State is BackupState.Applied or BackupState.ChangedOutside or BackupState.Missing;

    private string Status(ModuleInfo module)
    {
        var settings = SettingCatalog.All.Where(s => s.ModuleId == module.Id).ToList();
        if (settings.Count > 0 && !settings.Any(s => CompatibilityService.Evaluate(s, Windows).CanApply))
            return T("dash.unavailable");
        var active = _backups.Items.Count(i => i.Definition.ModuleId == module.Id && IsActive(i));
        return active == 0 ? T("dash.available") : $"{T("dash.available")}. {T("dash.changes", active)}";
    }

    public string WindowsText => $"{Windows.ProductName} {Windows.DisplayVersion}";
    public string SupportText => Windows.Support switch
    {
        SupportLevel.Supported => T("os.supported"),
        SupportLevel.Untested => T("os.untested"),
        _ => T("os.unsupported")
    };
    public bool IsSupported => Windows.Support == SupportLevel.Supported;

    public string AppThemeText => T("dash.apps", T("mode." + _theme.AppMode));
    public string SystemThemeText => T("dash.system", T("mode." + _theme.SystemMode));
    public string TransparencyText => T("dash.transparency", _theme.TransparencyEnabled switch
    {
        true => T("opt.onoff.1"),
        false => T("opt.onoff.0"),
        null => T("common.unknown")
    });

    public string Message { get => _message; private set => SetProperty(ref _message, value); }

    public RelayCommand NavigateCommand { get; }
    public RelayCommand OpenWindowsSettingsCommand { get; }
    public RelayCommand RefreshCommand { get; }

    public void Refresh()
    {
        _theme = _themes.Detect();
        _backups = _changes.GetBackups();
        OnPropertyChanged(nameof(Modules));
        OnPropertyChanged(nameof(ActiveModuleCount));
        OnPropertyChanged(nameof(ActiveModulesText));
        OnPropertyChanged(nameof(AppThemeText));
        OnPropertyChanged(nameof(SystemThemeText));
        OnPropertyChanged(nameof(TransparencyText));
    }

    private void Open(string? uri)
    {
        if (uri is null) return;
        Message = _launcher.Open(uri) ? "" : T("common.settingsFailed");
    }
}
