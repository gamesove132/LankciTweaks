using LankciTweaks.Backup;
using LankciTweaks.Compatibility;
using LankciTweaks.Core;
using LankciTweaks.Models;
using LankciTweaks.Services;
using static LankciTweaks.Localization.Loc;

namespace LankciTweaks.ViewModels;

/// <summary>One setting card: current value, pending choice, preview, confirm, apply.</summary>
public sealed class SettingViewModel : ObservableObject
{
    private readonly SettingChangeService _changes;
    private SettingState _state;
    private SettingOption? _selected;

    public SettingViewModel(SettingDefinition definition, SettingChangeService changes,
        IDialogService dialogs, NotificationCenter notifications)
    {
        Definition = definition;
        _changes = changes;
        _state = changes.GetState(definition);
        Options = definition.Options;
        _selected = CurrentOption();
        ApplyCommand = new AsyncRelayCommand(async _ =>
        {
            var target = SelectedOption!;
            var backup = changes.GetBackups().Items.FirstOrDefault(i => i.Definition.Id == definition.Id);
            var backupText = backup is null ? T("confirm.firstBackup") : T("confirm.hasBackup", backup.Original);
            var message = T("confirm.body", definition.Title, Definition.Label(_state.Current!.Value),
                target.Label, definition.RegistryPath, $"{backupText}\n\n{definition.ApplyNote}");
            if (!dialogs.Confirm(T("confirm.apply"), message, T("common.ok"))) return;
            var result = await Task.Run(() => _changes.Apply(definition.Id, target.Value));
            Refresh();
            notifications.Show(result.Message, result.Success);
        }, _ => CanApply);
    }

    public SettingDefinition Definition { get; }
    public IReadOnlyList<SettingOption> Options { get; }
    public string RegistryText => T("set.registry", Definition.RegistryPath);
    public bool IsEnabled => _state.Compatibility.CanApply && _state.Current is not null;

    public SettingOption? SelectedOption
    {
        get => _selected;
        set
        {
            if (!SetProperty(ref _selected, value)) return;
            OnPropertyChanged(nameof(PreviewText));
            ApplyCommand.RaiseCanExecuteChanged();
        }
    }

    public string CurrentText =>
        // An absent value's Windows 11 default says nothing about a system that lacks the feature.
        _state.Compatibility.Level == SupportLevel.Unsupported ? T("set.na")
        : T("set.current", _state.Current is { } v ? Definition.Label(v) : T("common.unknown"));
    public string PreviewText => CanApply
        ? T("set.preview", Definition.Label(_state.Current!.Value), SelectedOption!.Label) : "";
    public string CompatibilityText => _state.Problem ?? _state.Compatibility.Reason;
    public bool HasWarning => _state.Problem is not null || _state.Compatibility.Level != SupportLevel.Supported;
    public AsyncRelayCommand ApplyCommand { get; }

    private bool CanApply => IsEnabled && SelectedOption is { } o && o.Value != _state.Current;

    public void Refresh()
    {
        var previous = _state.Current;
        _state = _changes.GetState(Definition);
        // Keep a pending choice unless the real value changed.
        if (previous != _state.Current) SelectedOption = CurrentOption();
        OnPropertyChanged(nameof(CurrentText));
        OnPropertyChanged(nameof(PreviewText));
        OnPropertyChanged(nameof(CompatibilityText));
        OnPropertyChanged(nameof(HasWarning));
        OnPropertyChanged(nameof(IsEnabled));
        ApplyCommand.RaiseCanExecuteChanged();
    }

    private SettingOption? CurrentOption() => _state.Compatibility.Level == SupportLevel.Unsupported
        ? null
        : Options.FirstOrDefault(o => o.Value == _state.Current);
}
