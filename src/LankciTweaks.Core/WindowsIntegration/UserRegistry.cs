namespace LankciTweaks.WindowsIntegration;

public enum RegistryValueState { Missing, DWord, OtherType }

public readonly record struct RegistryValue(RegistryValueState State, int Number = 0)
{
    public static RegistryValue Missing => new(RegistryValueState.Missing);
    public static RegistryValue DWord(int number) => new(RegistryValueState.DWord, number);
}

public sealed class RegistryAccessException(string message, Exception? inner = null) : Exception(message, inner);

/// <summary>
/// HKEY_CURRENT_USER only. Unlike <see cref="IRegistryReader"/>, a failed read throws:
/// "access denied" must never be recorded as "the value did not exist".
/// </summary>
public interface IUserRegistry
{
    RegistryValue Read(string key, string name);
    void SetDWord(string key, string name, int value);
    void Delete(string key, string name);
}

public enum ChangeArea { Taskbar, Appearance }

/// <summary>Tells running applications to re-read settings.</summary>
public interface ISystemNotifier { void Notify(ChangeArea area); }

public interface IAccentColorProvider
{
    /// <summary>"#RRGGBB", or null when Windows does not report a colour.</summary>
    string? GetColorizationColor();
}
