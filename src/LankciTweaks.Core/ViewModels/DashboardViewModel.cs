using LankciTweaks.Backup;
using LankciTweaks.Compatibility;
using LankciTweaks.Core;
using LankciTweaks.Models;
using LankciTweaks.Services;
using LankciTweaks.WindowsIntegration;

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

    public string Title => "Dashboard";
    public WindowsInfo Windows { get; }
    public string AppVersion { get; }
    public string UpdateStatus => "Update checking is not implemented yet (Phase 5).";
    public IReadOnlyList<ModuleStatus> Modules =>
        ModuleCatalog.All.Select(m => new ModuleStatus(m.Id, m.Title, Status(m))).ToList();

    public int ActiveModuleCount => _backups.Items.Where(IsActive).Select(i => i.Definition.ModuleId).Distinct().Count();

    public string ActiveModulesText => _backups.Error
        ?? (ActiveModuleCount == 0
            ? "No LankciTweaks changes are active."
            : $"{_backups.Items.Count(IsActive)} setting(s) differ from their saved originals.");

    public IReadOnlyList<string> CompatibilityRows => SettingCatalog.All.Select(s =>
    {
        var result = CompatibilityService.Evaluate(s, Windows);
        return $"{s.Title}: {result.Level}. {result.Reason}";
    }).ToList();

    private static bool IsActive(BackupItem item) =>
        item.State is BackupState.Applied or BackupState.ChangedOutside or BackupState.Missing;

    private string Status(ModuleInfo module)
    {
        if (!module.IsImplemented) return module.StatusText;
        if (module.Id == "backup")
            return _backups.Error is null ? $"{_backups.Items.Count} backup(s) stored" : "Problem: changes disabled";

        var settings = SettingCatalog.All.Where(s => s.ModuleId == module.Id).ToList();
        if (!settings.Any(s => CompatibilityService.Evaluate(s, Windows).CanApply))
            return "Changes not available on this system";
        var active = _backups.Items.Count(i => i.Definition.ModuleId == module.Id && IsActive(i));
        return active == 0 ? "Available, no active changes" : $"Available, {active} active change(s)";
    }

    public string WindowsText => $"{Windows.ProductName} {Windows.DisplayVersion}";
    public string SupportText => Windows.Support switch
    {
        SupportLevel.Supported => "Supported build",
        SupportLevel.Untested => "Untested build: modifications stay disabled",
        _ => "Unsupported system: modifications stay disabled"
    };
    public bool IsSupported => Windows.Support == SupportLevel.Supported;

    public string AppThemeText => $"Apps: {_theme.AppMode}";
    public string SystemThemeText => $"Windows: {_theme.SystemMode}";
    public string TransparencyText => _theme.TransparencyEnabled switch
    {
        true => "Transparency effects: on",
        false => "Transparency effects: off",
        null => "Transparency effects: unknown"
    };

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
        Message = _launcher.Open(uri) ? "" : "Windows Settings could not be opened.";
    }
}
