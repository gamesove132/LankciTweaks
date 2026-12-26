namespace LankciTweaks.WindowsIntegration;

/// <summary>Read-only registry access. Phase 1 has no write path at all.</summary>
public interface IRegistryReader
{
    object? GetValue(RegistryRoot root, string key, string name);
}

public enum RegistryRoot { CurrentUser, LocalMachine }

public interface ISystemEnvironment
{
    Version OsVersion { get; }
    string Architecture { get; }
}
