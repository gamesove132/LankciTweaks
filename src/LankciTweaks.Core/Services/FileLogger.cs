namespace LankciTweaks.Services;

/// <summary>Local-only log with user paths and names removed. Never throws.</summary>
public sealed class FileLogger : ILogService
{
    private const long MaxBytes = 512 * 1024;
    private readonly string _path;
    private readonly string _profile;
    private readonly string _user;
    private readonly object _gate = new();

    public FileLogger(string path, string? profile = null, string? user = null)
    {
        _path = path;
        _profile = profile ?? Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        _user = user ?? Environment.UserName;
    }

    public void Info(string message) => Write("INFO", message);

    // Exception messages can embed file contents or paths, so only type, code and stack are kept.
    public void Error(string message, Exception? exception = null) =>
        Write("ERROR", exception is null
            ? message
            : $"{message} | {exception.GetType().FullName} (0x{exception.HResult:X8}){Environment.NewLine}{exception.StackTrace}");

    public string Redact(string text)
    {
        if (_profile.Length > 3)
            text = text.Replace(_profile, "%USERPROFILE%", StringComparison.OrdinalIgnoreCase);
        if (_user.Length > 2)
            text = text.Replace(_user, "%USERNAME%", StringComparison.OrdinalIgnoreCase);
        return text;
    }

    private void Write(string level, string message)
    {
        try
        {
            lock (_gate)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
                var file = new FileInfo(_path);
                if (file.Exists && file.Length > MaxBytes)
                    File.Move(_path, _path + ".old", overwrite: true);
                File.AppendAllText(_path, $"{DateTime.UtcNow:O} {level} {Redact(message)}{Environment.NewLine}");
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // Logging must never take the application down.
        }
    }
}
