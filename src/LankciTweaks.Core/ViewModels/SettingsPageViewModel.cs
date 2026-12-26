using LankciTweaks.Backup;
using LankciTweaks.Compatibility;
using LankciTweaks.Core;
using LankciTweaks.Services;
using static LankciTweaks.Localization.Loc;

namespace LankciTweaks.ViewModels;

/// <summary>Taskbar and Appearance pages.</summary>
public sealed class SettingsPageViewModel : ObservableObject, IRefreshable
{
    private readonly Func<IReadOnlyList<string>>? _info;
    private readonly Func<string?>? _color;

    public SettingsPageViewModel(string moduleId, string title, string summary, string windowsSettingsUri,
        SettingChangeService changes, IDialogService dialogs, NotificationCenter notifications,
        ISettingsLauncher launcher, Func<IReadOnlyList<string>>? info = null, Func<string?>? color = null,
        TaskbarEffectsViewModel? effects = null)
    {
        Title = title;
        Summary = summary;
        _info = info;
        _color = color;
        Effects = effects;
        Settings = SettingCatalog.All.Where(s => s.ModuleId == moduleId)
            .Select(s => new SettingViewModel(s, changes, dialogs, notifications)).ToList();
        OpenWindowsSettingsCommand = new RelayCommand(_ =>
        {
            if (!launcher.Open(windowsSettingsUri)) notifications.Show(T("common.settingsFailed"), false);
        });
    }

    public string Title { get; }
    public TaskbarEffectsViewModel? Effects { get; }
    public bool HasEffects => Effects is not null;
    public string Summary { get; }
    public IReadOnlyList<SettingViewModel> Settings { get; }
    public IReadOnlyList<string> Info => _info?.Invoke() ?? [];
    public string? ColorHex => _color?.Invoke();
    public bool HasColor => ColorHex is not null;
    public RelayCommand OpenWindowsSettingsCommand { get; }

    public void Refresh()
    {
        foreach (var setting in Settings) setting.Refresh();
        Effects?.Reload();
        OnPropertyChanged(nameof(Info));
        OnPropertyChanged(nameof(ColorHex));
        OnPropertyChanged(nameof(HasColor));
    }
}
