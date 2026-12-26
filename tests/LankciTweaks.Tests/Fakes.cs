using LankciTweaks.Backup;
using LankciTweaks.Models;
using LankciTweaks.Services;
using LankciTweaks.WindowsIntegration;

namespace LankciTweaks.Tests;

internal sealed class FakeUserRegistry : IUserRegistry
{
    public Dictionary<string, RegistryValue> Values { get; } = [];
    public bool DenyRead, DenyWrite, IgnoreNextWrite;
    public int Writes;

    public static string Path(string key, string name) => key + "|" + name;

    public RegistryValue Read(string key, string name) =>
        DenyRead ? throw new RegistryAccessException("denied")
        : Values.TryGetValue(Path(key, name), out var v) ? v : RegistryValue.Missing;

    public void SetDWord(string key, string name, int value) => Write(() => Values[Path(key, name)] = RegistryValue.DWord(value));
    public void Delete(string key, string name) => Write(() => Values.Remove(Path(key, name)));

    private void Write(Action action)
    {
        if (DenyWrite) throw new RegistryAccessException("denied");
        Writes++;
        if (IgnoreNextWrite) { IgnoreNextWrite = false; return; }
        action();
    }
}

internal sealed class FakeNotifier : ISystemNotifier
{
    public int Count;
    public void Notify(ChangeArea area) => Count++;
}

internal sealed class FakeVersions(int build, SupportLevel support = SupportLevel.Supported) : IWindowsVersionService
{
    public WindowsInfo Detect() => new(build >= 22000 ? WindowsFamily.Windows11 : WindowsFamily.Windows10,
        build, 1, "test", "Professional", "x64", support);
}

internal sealed class FakeStore : IBackupStore
{
    private readonly BackupDocument _document = new() { SchemaVersion = 1 };
    public bool FailSave;
    public BackupDocument Load() => _document;
    public void Save(BackupDocument document)
    {
        if (FailSave) throw new BackupUnavailableException("disk full");
    }
}

internal sealed class FakeDialogs(bool answer) : IDialogService
{
    public bool Answer = answer;
    public string LastMessage = "";
    public bool Confirm(string title, string message, string confirmText)
    {
        LastMessage = message;
        return Answer;
    }
}

internal sealed class NullLog : ILogService
{
    public void Info(string message) { }
    public void Error(string message, Exception? exception = null) { }
}
