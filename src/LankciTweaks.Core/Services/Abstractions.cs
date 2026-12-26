using LankciTweaks.Models;

namespace LankciTweaks.Services;

public interface ILogService
{
    void Info(string message);
    void Error(string message, Exception? exception = null);
}

public interface ISettingsStore
{
    AppSettings Load();
    bool Save(AppSettings settings);
}

/// <summary>Opens a page of the Windows Settings app.</summary>
public interface ISettingsLauncher
{
    bool Open(string uri);
}
