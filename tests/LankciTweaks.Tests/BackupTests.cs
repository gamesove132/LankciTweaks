using LankciTweaks.Backup;
using LankciTweaks.Compatibility;
using LankciTweaks.Models;
using LankciTweaks.Services;
using LankciTweaks.ViewModels;
using LankciTweaks.WindowsIntegration;
using Xunit;

namespace LankciTweaks.Tests;

public sealed class BackupTests : IDisposable
{
    private const string Align = SettingCatalog.TaskbarAlignment;
    private const string Glass = SettingCatalog.Transparency;

    private readonly string _dir = Directory.CreateTempSubdirectory("lankci2").FullName;
    private readonly FakeUserRegistry _registry = new();
    private readonly FakeNotifier _notifier = new();

    public void Dispose() => Directory.Delete(_dir, true);

    private string BackupPath => Path.Combine(_dir, "backups.json");

    private SettingChangeService Service(int build = 26100, SupportLevel support = SupportLevel.Supported,
        IBackupStore? store = null) =>
        new(_registry, store ?? new JsonBackupStore(BackupPath, new NullLog()),
            new FakeVersions(build, support), _notifier, new NullLog());

    private static string Key(string id)
    {
        var s = SettingCatalog.Find(id)!;
        return FakeUserRegistry.Path(s.Key, s.ValueName);
    }

    private RegistryValue Value(string id) => _registry.Values.GetValueOrDefault(Key(id));
    private void Set(string id, int value) => _registry.Values[Key(id)] = RegistryValue.DWord(value);

    [Fact]
    public void Keeps_the_first_original_and_restores_it_after_restart()
    {
        Set(Align, 1);
        var service = Service();
        Assert.True(service.Apply(Align, 0).Success);
        Assert.True(service.Apply(Align, 1).Success);
        Assert.True(service.Apply(Align, 0).Success);

        var item = Single(Service().GetBackups());
        Assert.Equal(1, item.Entry.OriginalValue);
        Assert.Equal(BackupState.Applied, item.State);
        Assert.True(Service().Restore(Align).Success);
        Assert.Equal(RegistryValue.DWord(1), Value(Align));
        Assert.Equal(4, Service().GetBackups().History.Count);
    }

    [Fact]
    public void Restore_deletes_a_value_that_did_not_exist()
    {
        var service = Service();
        Assert.True(service.Apply(Align, 0).Success);
        Assert.True(service.Restore(Align).Success);
        Assert.False(_registry.Values.ContainsKey(Key(Align)));
    }

    [Fact]
    public void Selecting_the_current_value_writes_nothing()
    {
        Assert.True(Service().Apply(Align, 1).Success); // absent means Center
        Assert.Equal(0, _registry.Writes);
        Assert.False(File.Exists(BackupPath));
    }

    [Theory]
    [InlineData(19045, SupportLevel.Supported)]
    [InlineData(99999, SupportLevel.Untested)]
    [InlineData(26100, SupportLevel.Unsupported)]
    public void Refuses_taskbar_changes_where_not_supported(int build, SupportLevel support)
    {
        Assert.False(Service(build, support).Apply(Align, 0).Success);
        Assert.Equal(0, _registry.Writes);
    }

    [Fact]
    public void Transparency_works_on_Windows_10() => Assert.True(Service(19045).Apply(Glass, 0).Success);

    [Fact]
    public void Restore_stays_available_on_an_untested_build()
    {
        Set(Align, 1);
        Service().Apply(Align, 0);
        Assert.True(Service(99999, SupportLevel.Untested).Restore(Align).Success);
        Assert.Equal(RegistryValue.DWord(1), Value(Align));
    }

    [Fact]
    public void Rejects_unknown_settings_values_and_types()
    {
        Assert.False(Service().Apply("x.y", 0).Success);
        Assert.False(Service().Apply(Align, 7).Success);
        _registry.Values[Key(Align)] = new RegistryValue(RegistryValueState.OtherType);
        Assert.False(Service().Apply(Align, 0).Success);
        Assert.Equal(0, _registry.Writes);
    }

    [Fact]
    public void Nothing_is_written_when_the_backup_cannot_be_saved()
    {
        Assert.False(Service(store: new FakeStore { FailSave = true }).Apply(Align, 0).Success);
        Assert.Equal(0, _registry.Writes);
    }

    [Theory]
    [InlineData("{ broken")]
    [InlineData("{}")]
    [InlineData("null")]
    public void Damaged_backup_blocks_changes_and_is_left_alone(string content)
    {
        File.WriteAllText(BackupPath, content);
        var service = Service();
        Assert.False(service.Apply(Align, 0).Success);
        Assert.False(service.RestoreAll().Success);
        Assert.Equal(0, _registry.Writes);
        Assert.Equal(content, File.ReadAllText(BackupPath));
    }

    [Fact]
    public void Deleted_backup_with_a_previous_copy_blocks_changes()
    {
        var service = Service();
        service.Apply(Align, 0);
        service.Apply(Align, 1);
        File.Delete(BackupPath);
        Assert.False(service.Apply(Align, 0).Success);
    }

    [Fact]
    public void Permission_errors_are_reported_without_recording_a_false_original()
    {
        _registry.DenyRead = true;
        Assert.False(Service().Apply(Align, 0).Success);
        Assert.False(File.Exists(BackupPath));

        _registry.DenyRead = false;
        _registry.DenyWrite = true;
        Assert.False(Service().Apply(Align, 0).Success);
        Assert.False(_registry.Values.ContainsKey(Key(Align)));
        Assert.Equal(0, Service().GetBackups().Items.Count);
    }

    [Fact]
    public void Unverified_write_is_rolled_back()
    {
        Set(Align, 1);
        _registry.IgnoreNextWrite = true;
        var result = Service().Apply(Align, 0);
        Assert.False(result.Success);
        Assert.Equal(RegistryValue.DWord(1), Value(Align));
        Assert.False(Service().GetBackups().History[0].Success);
    }

    [Fact]
    public void Detects_outside_and_missing_values()
    {
        Set(Glass, 1);
        var service = Service();
        service.Apply(Glass, 0);
        Set(Glass, 5);
        Assert.Equal(BackupState.ChangedOutside, Single(service.GetBackups()).State);
        _registry.Values.Remove(Key(Glass));
        Assert.Equal(BackupState.Missing, Single(service.GetBackups()).State);
        _registry.DenyRead = true;
        Assert.Equal(BackupState.Unreadable, Single(service.GetBackups()).State);
    }

    [Fact]
    public void Restore_all_restores_every_setting()
    {
        var service = Service();
        service.Apply(Align, 0);
        service.Apply(Glass, 0);
        Assert.True(service.RestoreAll().Success);
        Assert.Equal(0, _registry.Values.Count);
    }

    [Fact]
    public void Replacing_a_backup_is_a_separate_explicit_step()
    {
        Set(Glass, 1);
        var service = Service();
        service.Apply(Glass, 0);
        Assert.True(service.ReplaceBackup(Glass).Success);
        Assert.Equal(0, Single(service.GetBackups()).Entry.OriginalValue);
    }

    [Fact]
    public async Task Cancelled_confirmation_changes_nothing()
    {
        var dialogs = new FakeDialogs(false);
        var notifications = new NotificationCenter();
        var setting = new SettingViewModel(SettingCatalog.Find(Align)!, Service(), dialogs, notifications);
        Assert.False(setting.ApplyCommand.CanExecute(null));
        setting.SelectedOption = setting.Options[0];
        await setting.ApplyCommand.ExecuteAsync(null);
        Assert.Equal(0, _registry.Writes);

        dialogs.Answer = true;
        await setting.ApplyCommand.ExecuteAsync(null);
        Assert.Equal("Current: Left", setting.CurrentText);
        Assert.False(notifications.IsError);
    }

    [Fact]
    public async Task Backup_page_restores_only_after_confirmation_and_creating_pages_writes_nothing()
    {
        var service = Service();
        var dialogs = new FakeDialogs(false);
        var page = new BackupViewModel(service, dialogs, new NotificationCenter());
        Assert.True(page.IsEmpty);
        Assert.Equal(0, _registry.Writes);

        service.Apply(Align, 0);
        page.Refresh();
        await page.RestoreAllCommand.ExecuteAsync(null);
        Assert.Equal(RegistryValue.DWord(0), Value(Align));
        dialogs.Answer = true;
        await page.RestoreCommand.ExecuteAsync(page.Rows[0]);
        Assert.False(_registry.Values.ContainsKey(Key(Align)));
    }

    private static BackupItem Single(BackupOverview overview)
    {
        Assert.Equal(1, overview.Items.Count);
        return overview.Items[0];
    }
}
