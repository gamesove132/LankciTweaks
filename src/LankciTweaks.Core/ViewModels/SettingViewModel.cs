using LankciTweaks.Backup;
using LankciTweaks.Compatibility;
using LankciTweaks.Core;
using LankciTweaks.Models;
using LankciTweaks.Services;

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
        _selected = CurrentOption();
        ApplyCommand = new AsyncRelayCommand(async _ =>
        {
            var target = SelectedOption!;
            var backup = changes.GetBackups().Items.FirstOrDefault(i => i.Definition.Id == definition.Id);
            var backupText = backup is null
                ? "The original value is backed up first."
                : $"A backup already exists. Restore will return to: {backup.Original}";
            var message = $"{definition.Title}\n\n{CurrentText}\nNew: {target.Label}\n\n" +
                          $"Writes {definition.RegistryPath}\nThis is not a supported Microsoft API.\n" +
                          $"{backupText}\n\n{definition.ApplyNote}";
            if (!dialogs.Confirm("Apply this change?", message, "Apply")) return;
            var result = await Task.Run(() => _changes.Apply(definition.Id, target.Value));
            Refresh();
            notifications.Show(result.Message, result.Success);
        }, _ => CanApply);
    }

    public SettingDefinition Definition { get; }
    public IReadOnlyList<SettingOption> Options => Definition.Options;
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

    public string CurrentText => _state.Current is { } v ? $"Current: {Definition.Label(v)}" : "Current: unknown";
    public string PreviewText => CanApply ? $"Preview: {Definition.Label(_state.Current!.Value)} → {SelectedOption!.Label}" : "";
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

    private SettingOption? CurrentOption() => Options.FirstOrDefault(o => o.Value == _state.Current);
}
