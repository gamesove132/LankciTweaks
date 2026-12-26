using LankciTweaks.Compatibility;
using LankciTweaks.Models;
using LankciTweaks.Services;
using LankciTweaks.WindowsIntegration;

namespace LankciTweaks.Backup;

public sealed record ChangeResult(bool Success, string Message);

/// <param name="Current">Effective value (Windows default when absent); null if it cannot be used.</param>
public sealed record SettingState(SettingDefinition Definition, CompatibilityResult Compatibility, int? Current, string? Problem);

public sealed record BackupItem(
    SettingDefinition Definition, BackupEntry Entry, BackupState State, string Original, string Current);

public sealed record BackupOverview(string? Error, IReadOnlyList<BackupItem> Items, IReadOnlyList<HistoryRecord> History);

/// <summary>The single path through which Windows settings are changed.</summary>
public sealed class SettingChangeService(
    IUserRegistry registry,
    IBackupStore store,
    IWindowsVersionService versions,
    ISystemNotifier notifier,
    ILogService log,
    TimeProvider? time = null)
{
    private const int HistoryLimit = 200;
    private readonly object _gate = new();
    private readonly TimeProvider _time = time ?? TimeProvider.System;
    private readonly Lazy<WindowsInfo> _windows = new(versions.Detect);

    public WindowsInfo Windows => _windows.Value;

    public SettingState GetState(SettingDefinition setting)
    {
        var compatibility = CompatibilityService.Evaluate(setting, Windows);
        try
        {
            var value = Read(setting);
            return value.State == RegistryValueState.OtherType
                ? new(setting, compatibility, null, "The registry value has an unexpected type and will not be changed.")
                : new(setting, compatibility, Effective(setting, value), null);
        }
        catch (RegistryAccessException e)
        {
            return new(setting, compatibility, null, e.Message);
        }
    }

    public ChangeResult Apply(string settingId, int target)
    {
        lock (_gate)
        {
            var setting = SettingCatalog.Find(settingId);
            if (setting is null || setting.Options.All(o => o.Value != target))
                return new(false, "That setting or value is not allowed.");

            var compatibility = CompatibilityService.Evaluate(setting, Windows);
            if (!compatibility.CanApply) return new(false, compatibility.Reason);

            try
            {
                var before = Read(setting);
                if (before.State == RegistryValueState.OtherType)
                    return new(false, "The registry value has an unexpected type. Nothing was changed.");
                if (Effective(setting, before) == target)
                    return new(true, $"{setting.Title} is already {setting.Label(target)}. Nothing was changed.");

                var document = store.Load();
                var existing = document.Entries.FirstOrDefault(e => e.SettingId == setting.Id);
                var now = Now();
                var entry = (existing ?? new BackupEntry
                {
                    SettingId = setting.Id,
                    Existed = before.State == RegistryValueState.DWord,
                    OriginalValue = before.Number,
                    CreatedUtc = now,
                    ModifiedUtc = now,
                    WindowsVersion = WindowsText()
                }) with { AppliedValue = target, ModifiedUtc = now };

                // The backup reaches disk before the registry is touched.
                Put(document, entry);
                store.Save(document);

                var error = WriteAndVerify(setting, RegistryValue.DWord(target));
                if (error is not null)
                {
                    var rolledBack = IsValue(setting, before) || WriteAndVerify(setting, before) is null;
                    // A backup made only for this failed attempt would go stale, so drop it.
                    if (existing is null && rolledBack) document.Entries.RemoveAll(e => e.SettingId == setting.Id);
                    else Put(document, entry with { AppliedValue = existing?.AppliedValue });
                    Record(document, setting, "Apply", before, RegistryValue.DWord(target), false);
                    TrySave(document);
                    return new(false, rolledBack
                        ? $"{error} The previous value is in place."
                        : $"{error} Rollback also failed: check this setting in Windows Settings.");
                }

                Record(document, setting, "Apply", before, RegistryValue.DWord(target), true);
                var saved = TrySave(document);
                Notify(setting);
                log.Info($"Applied {setting.Id}={target}.");
                return new(true, $"{setting.Title} set to {setting.Label(target)}. {setting.ApplyNote}"
                    + (saved ? "" : " The history entry could not be saved; the backup itself is safe."));
            }
            catch (Exception e) when (e is RegistryAccessException or BackupUnavailableException)
            {
                log.Error($"Apply {setting.Id} failed.", e);
                return new(false, $"{e.Message} Nothing was changed.");
            }
        }
    }

    public ChangeResult Restore(string settingId)
    {
        lock (_gate)
        {
            try
            {
                var document = store.Load();
                var entry = document.Entries.FirstOrDefault(e => e.SettingId == settingId);
                var setting = SettingCatalog.Find(settingId);
                if (entry is null || setting is null) return new(false, "There is no usable backup for this setting.");

                // Restoring is allowed on untested builds: the user must always be able to go back.
                if (Windows.Family == WindowsFamily.Unknown) return new(false, "This system is not supported.");

                var before = Read(setting);
                var original = Original(entry);
                if (before == original)
                {
                    Put(document, entry with { AppliedValue = null });
                    store.Save(document);
                    return new(true, $"{setting.Title} already has its original value.");
                }

                var error = WriteAndVerify(setting, original);
                Record(document, setting, "Restore", before, original, error is null);
                if (error is null) Put(document, entry with { AppliedValue = null, ModifiedUtc = Now() });
                var saved = TrySave(document);
                if (error is not null) return new(false, error);

                Notify(setting);
                log.Info($"Restored {setting.Id}.");
                return new(true, $"{setting.Title} restored. {setting.ApplyNote}"
                    + (saved ? "" : " The history entry could not be saved."));
            }
            catch (Exception e) when (e is RegistryAccessException or BackupUnavailableException)
            {
                log.Error("Restore failed.", e);
                return new(false, e.Message);
            }
        }
    }

    /// <summary>Restores every backed-up setting; one failure does not stop the others.</summary>
    public ChangeResult RestoreAll()
    {
        lock (_gate)
        {
            var overview = GetBackups();
            if (overview.Error is not null) return new(false, overview.Error);

            var pending = overview.Items.Where(i => i.State != BackupState.Original).ToList();
            if (pending.Count == 0) return new(true, "Everything already has its original value.");

            var failures = pending
                .Select(i => (i.Definition.Title, Result: Restore(i.Definition.Id)))
                .Where(x => !x.Result.Success)
                .Select(x => $"{x.Title}: {x.Result.Message}")
                .ToList();

            return failures.Count == 0
                ? new(true, $"Restored {pending.Count} setting(s). Sign out and in if something has not updated.")
                : new(false, $"Restored {pending.Count - failures.Count} of {pending.Count}. {string.Join(" ", failures)}");
        }
    }

    /// <summary>Replaces the saved original with the current value. Callers must confirm with the user first.</summary>
    public ChangeResult ReplaceBackup(string settingId)
    {
        lock (_gate)
        {
            try
            {
                var document = store.Load();
                var entry = document.Entries.FirstOrDefault(e => e.SettingId == settingId);
                var setting = SettingCatalog.Find(settingId);
                if (entry is null || setting is null) return new(false, "There is no backup for this setting.");

                var current = Read(setting);
                if (current.State == RegistryValueState.OtherType)
                    return new(false, "The current value has an unexpected type. The backup was kept.");

                Put(document, entry with
                {
                    Existed = current.State == RegistryValueState.DWord,
                    OriginalValue = current.Number,
                    AppliedValue = null,
                    CreatedUtc = Now(),
                    ModifiedUtc = Now(),
                    WindowsVersion = WindowsText()
                });
                Record(document, setting, "Replace backup", Original(entry), current, true);
                store.Save(document);
                return new(true, $"The current value of {setting.Title} is now its saved original.");
            }
            catch (Exception e) when (e is RegistryAccessException or BackupUnavailableException)
            {
                log.Error("Replacing a backup failed.", e);
                return new(false, $"{e.Message} The backup was kept.");
            }
        }
    }

    public BackupOverview GetBackups()
    {
        lock (_gate)
        {
            BackupDocument document;
            try { document = store.Load(); }
            catch (BackupUnavailableException e) { return new(e.Message, [], []); }

            var items = new List<BackupItem>();
            foreach (var entry in document.Entries)
            {
                if (SettingCatalog.Find(entry.SettingId) is not { } setting) continue; // unknown ids are never written
                var original = Original(entry);
                var originalText = Describe(setting, original);
                try
                {
                    var current = Read(setting);
                    var state =
                        current == original ? BackupState.Original
                        : current.State == RegistryValueState.Missing ? BackupState.Missing
                        : entry.AppliedValue is { } a && current == RegistryValue.DWord(a) ? BackupState.Applied
                        : BackupState.ChangedOutside;
                    items.Add(new(setting, entry, state, originalText, Describe(setting, current)));
                }
                catch (RegistryAccessException)
                {
                    items.Add(new(setting, entry, BackupState.Unreadable, originalText, "Cannot be read"));
                }
            }
            return new(null, items, document.History.AsEnumerable().Reverse().ToList());
        }
    }

    private bool IsValue(SettingDefinition s, RegistryValue value)
    {
        try { return Read(s) == value; }
        catch (RegistryAccessException) { return false; }
    }

    private RegistryValue Read(SettingDefinition s) => registry.Read(s.Key, s.ValueName);

    private static int Effective(SettingDefinition s, RegistryValue v) =>
        v.State == RegistryValueState.DWord ? v.Number : s.DefaultValue;

    private static RegistryValue Original(BackupEntry e) =>
        e.Existed ? RegistryValue.DWord(e.OriginalValue) : RegistryValue.Missing;

    private static string Describe(SettingDefinition s, RegistryValue v) => v.State switch
    {
        RegistryValueState.Missing => $"Not set (Windows default: {s.Label(s.DefaultValue)})",
        RegistryValueState.DWord => s.Label(v.Number),
        _ => "Unexpected type"
    };

    /// <returns>Null on success, otherwise a message.</returns>
    private string? WriteAndVerify(SettingDefinition s, RegistryValue value)
    {
        try
        {
            if (value.State == RegistryValueState.Missing) registry.Delete(s.Key, s.ValueName);
            else registry.SetDWord(s.Key, s.ValueName, value.Number);
            return Read(s) == value ? null : "Windows did not keep the new value.";
        }
        catch (RegistryAccessException e)
        {
            log.Error($"Writing {s.Id} failed.", e);
            return e.Message;
        }
    }

    private static void Put(BackupDocument document, BackupEntry entry)
    {
        var index = document.Entries.FindIndex(e => e.SettingId == entry.SettingId);
        if (index < 0) document.Entries.Add(entry);
        else document.Entries[index] = entry;
    }

    private void Record(BackupDocument document, SettingDefinition s, string action,
        RegistryValue before, RegistryValue after, bool success)
    {
        document.History.Add(new(Now(), s.Id, action, Describe(s, before), Describe(s, after), success, WindowsText()));
        if (document.History.Count > HistoryLimit)
            document.History.RemoveRange(0, document.History.Count - HistoryLimit);
    }

    private bool TrySave(BackupDocument document)
    {
        try { store.Save(document); return true; }
        catch (BackupUnavailableException) { return false; } // already logged by the store
    }

    private void Notify(SettingDefinition s)
    {
        try { notifier.Notify(s.Area); }
        catch (Exception e) { log.Error("Windows could not be notified of the change.", e); }
    }

    private DateTime Now() => _time.GetUtcNow().UtcDateTime;

    private string WindowsText() =>
        $"{Windows.ProductName} {Windows.DisplayVersion} build {Windows.BuildText} {Windows.Edition} {Windows.Architecture}";
}
