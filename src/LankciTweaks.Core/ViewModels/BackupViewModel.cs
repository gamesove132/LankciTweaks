using LankciTweaks.Backup;
using LankciTweaks.Compatibility;
using LankciTweaks.Core;
using LankciTweaks.Services;
using LankciTweaks.WindowsIntegration;
using static LankciTweaks.Localization.Loc;

namespace LankciTweaks.ViewModels;

public sealed record BackupRow(
    string Id, string Title, string Original, string Current, string Status, string Saved, bool CanRestore);

public sealed class BackupViewModel : ObservableObject, IRefreshable
{
    private readonly SettingChangeService _changes;
    private BackupOverview _overview;

    public BackupViewModel(SettingChangeService changes, IDialogService dialogs, NotificationCenter notifications,
        Action? afterRestoreAll = null)
    {
        _changes = changes;
        _overview = changes.GetBackups();

        AsyncRelayCommand Command(Func<BackupRow?, (string Title, string Text, string Button)> ask,
            Func<BackupRow?, ChangeResult> run, Func<object?, bool>? canRun = null, Action? then = null) =>
            new(async parameter =>
            {
                var row = parameter as BackupRow;
                var (title, text, button) = ask(row);
                if (!dialogs.Confirm(title, text, button)) return;
                var result = await Task.Run(() => run(row));
                then?.Invoke();
                Refresh();
                notifications.Show(result.Message, result.Success);
            }, canRun);

        RestoreCommand = Command(
            r => (T("backup.confirmOne"), $"{r!.Title}\n\n{r.Current} → {r.Original}\n{r.Status}", T("backup.restoreDo")),
            r => _changes.Restore(r!.Id),
            p => p is BackupRow { CanRestore: true });

        ReplaceCommand = Command(
            r => (T("backup.keep"), $"{r!.Title}\n\n{r.Original} → {r.Current}\n\n{T("backup.confirmReplace")}", T("common.ok")),
            r => _changes.ReplaceBackup(r!.Id),
            p => p is BackupRow { CanRestore: true });

        RestoreAllCommand = Command(
            _ => (T("backup.restoreAll"),
                  T("backup.confirmAll") + "\n\n" +
                  string.Join("\n", Rows.Where(r => r.CanRestore).Select(r => $"{r.Title}: {r.Current} → {r.Original}")),
                  T("backup.restoreDo")),
            _ => _changes.RestoreAll(),
            then: afterRestoreAll);
    }

    public string Title => T("nav.backup");
    public string Error => _overview.Error ?? "";
    public bool HasError => _overview.Error is not null;
    public bool IsEmpty => !HasError && _overview.Items.Count == 0;

    public IReadOnlyList<BackupRow> Rows => _overview.Items.Select(i => new BackupRow(
        i.Definition.Id,
        i.Definition.Title,
        i.Original,
        i.Current,
        StatusText(i.State),
        T("backup.saved", i.Entry.CreatedUtc.ToLocalTime().ToString("g"), i.Entry.WindowsVersion),
        i.State is not (BackupState.Original or BackupState.Unreadable))).ToList();

    public IReadOnlyList<string> History => _overview.History.Select(h =>
    {
        var setting = SettingCatalog.Find(h.SettingId);
        string Show(string code) =>
            setting is null ? code
            : code.Length == 0 ? SettingChangeService.Describe(setting, RegistryValue.Missing)
            : int.TryParse(code, out var n) ? setting.Label(n) : code;
        return $"{h.TimeUtc.ToLocalTime():g}  {setting?.Title ?? h.SettingId}: {Show(h.Before)} → {Show(h.After)}" +
               (h.Success ? "" : " " + T("backup.failedMark"));
    }).ToList();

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

    private static string StatusText(BackupState state) => T("state." + state);
}
