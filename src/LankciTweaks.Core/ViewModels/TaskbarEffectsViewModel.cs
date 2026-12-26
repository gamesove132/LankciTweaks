using LankciTweaks.Compatibility;
using LankciTweaks.Core;
using LankciTweaks.Models;
using LankciTweaks.Services;
using LankciTweaks.Taskbar;
using static LankciTweaks.Localization.Loc;

namespace LankciTweaks.ViewModels;

public sealed record StyleChoice(TaskbarStyle Value, string Label)
{
    public override string ToString() => Label;
}

/// <summary>Edits a draft; nothing changes until the user presses Apply and confirms.</summary>
public sealed class TaskbarEffectsViewModel : ObservableObject
{
    public TaskbarEffectsViewModel(AppSettings settings, Action save, CompatibilityResult compatibility,
        ITaskbarEffectsHost host, IDialogService dialogs, NotificationCenter notifications)
    {
        _settings = settings;
        _loaded = settings.Effects.Copy();
        Draft = settings.Effects.Copy();
        IsEnabled = compatibility.CanApply;
        CompatibilityText = compatibility.Reason;
        ApplyCommand = new RelayCommand(_ =>
        {
            if (Draft.Color.Length > 0 && !HexColor.IsValid(Draft.Color))
            {
                notifications.Show(T("fx.badColor"), false);
                return;
            }
            // Turning everything off needs no warning.
            if (Draft.AnyActive && !dialogs.Confirm(T("fx.title"), T("fx.confirm"), T("common.ok"))) return;
            Draft.Sanitize();
            settings.Effects = Draft.Copy();
            _loaded = Draft.Copy();
            save();
            host.Update();
            notifications.Show(T("fx.saved"), true);
        }, _ => IsEnabled);
    }

    private readonly AppSettings _settings;
    private TaskbarEffectSettings _loaded;

    public TaskbarEffectSettings Draft { get; private set; }

    /// <summary>Picks up changes made elsewhere (profiles, Restore All) without discarding an unsaved draft otherwise.</summary>
    public void Reload()
    {
        var now = _settings.Effects;
        if ((now.Center, now.OwnButton, now.Style, now.Color, now.Opacity, now.ApplyOnStartup) ==
            (_loaded.Center, _loaded.OwnButton, _loaded.Style, _loaded.Color, _loaded.Opacity, _loaded.ApplyOnStartup))
            return;
        _loaded = now.Copy();
        Draft = now.Copy();
        OnPropertyChanged(nameof(Draft));
    }
    public bool IsEnabled { get; }
    public string CompatibilityText { get; }
    public IReadOnlyList<StyleChoice> Styles { get; } = Enum.GetValues<TaskbarStyle>()
        .Select(s => new StyleChoice(s, T($"fx.style.{(int)s}"))).ToList();
    public RelayCommand ApplyCommand { get; }
}
