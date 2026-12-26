using LankciTweaks.Backup;
using LankciTweaks.Compatibility;
using LankciTweaks.Core;
using LankciTweaks.Services;

namespace LankciTweaks.ViewModels;

public sealed record BackupRow(
    string Id, string Title, string Original, string Current, string Status, string Saved, bool CanRestore);

public sealed class BackupViewModel : ObservableObject, IRefreshable
{
    private readonly SettingChangeService _changes;
    private BackupOverview _overview;

    public BackupViewModel(SettingChangeService changes, IDialogService dialogs, NotificationCenter notifications)
    {
        _changes = changes;
        _overview = changes.GetBackups();

        AsyncRelayCommand Command(Func<BackupRow?, (string Title, string Text, string Button)> ask,
            Func<BackupRow?, ChangeResult> run, Func<object?, bool>? canRun = null) =>
            new(async parameter =>
            {
                var row = parameter as BackupRow;
                var (title, text, button) = ask(row);
                if (!dialogs.Confirm(title, text, button)) return;
                var result = await Task.Run(() => run(row));
                Refresh();
                notifications.Show(result.Message, result.Success);
            }, canRun);

        RestoreCommand = Command(
            r => ("Restore original value?",
                  $"{r!.Title}\n\nCurrent: {r.Current}\nRestore to: {r.Original}\nStatus: {r.Status}", "Restore"),
            r => _changes.Restore(r!.Id),
            p => p is BackupRow { CanRestore: true });

        ReplaceCommand = Command(
            r => ("Replace the saved original?",
                  $"{r!.Title}\n\nSaved original: {r.Original}\nWill be replaced by: {r.Current}\n\n" +
                  "You will no longer be able to restore the old value.", "Replace backup"),
            r => _changes.ReplaceBackup(r!.Id),
            p => p is BackupRow { CanRestore: true });

        RestoreAllCommand = Command(
            _ => ("Restore all settings?",
                  "Every setting LankciTweaks changed will be put back to its saved original:\n\n" +
                  string.Join("\n", Rows.Where(r => r.CanRestore).Select(r => $"{r.Title}: {r.Current} → {r.Original}")),
                  "Restore all"),
            _ => _changes.RestoreAll(),
            _ => Rows.Any(r => r.CanRestore));
    }

    public string Title => "Backup & Recovery";
    public string Error => _overview.Error ?? "";
    public bool HasError => _overview.Error is not null;
    public bool IsEmpty => !HasError && _overview.Items.Count == 0;

    public IReadOnlyList<BackupRow> Rows => _overview.Items.Select(i => new BackupRow(
        i.Definition.Id,
        i.Definition.Title,
        i.Original,
        i.Current,
        StatusText(i.State),
        $"Saved {i.Entry.CreatedUtc.ToLocalTime():yyyy-MM-dd HH:mm} on {i.Entry.WindowsVersion}",
        i.State is not (BackupState.Original or BackupState.Unreadable))).ToList();

    public IReadOnlyList<string> History => _overview.History.Select(h =>
        $"{h.TimeUtc.ToLocalTime():yyyy-MM-dd HH:mm}  {h.Action}: " +
        $"{SettingCatalog.Find(h.SettingId)?.Title ?? h.SettingId}, {h.Before} → {h.After}" +
        (h.Success ? "" : " (failed)")).ToList();

    public AsyncRelayCommand RestoreCommand { get; }
    public AsyncRelayCommand ReplaceCommand { get; }
    public AsyncRelayCommand RestoreAllCommand { get; }

    public void Refresh()
    {
        _overview = _changes.GetBackups();
        foreach (var name in new[] { nameof(Rows), nameof(History), nameof(Error), nameof(HasError), nameof(IsEmpty) })
            OnPropertyChanged(name);
        RestoreAllCommand.RaiseCanExecuteChanged();
    }

    private static string StatusText(BackupState state) => state switch
    {
        BackupState.Original => "Original value in place",
        BackupState.Applied => "Changed by LankciTweaks",
        BackupState.ChangedOutside => "Changed outside LankciTweaks",
        BackupState.Missing => "Registry value is missing",
        _ => "Cannot be read (permissions)"
    };
}
