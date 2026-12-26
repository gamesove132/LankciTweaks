using System.Text.Json;
using LankciTweaks.Models;

namespace LankciTweaks.Services;

public sealed class JsonSettingsStore(string path, ILogService log) : ISettingsStore
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

    public AppSettings Load()
    {
        try
        {
            if (!File.Exists(path)) return new AppSettings();
            var settings = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(path), Options);
            return (settings ?? new AppSettings()).Sanitize();
        }
        catch (JsonException e)
        {
            log.Error("Settings file is invalid; keeping a copy and using defaults.", e);
            TryPreserveCorruptFile();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            log.Error("Settings could not be read.", e);
        }
        return new AppSettings();
    }

    public bool Save(AppSettings settings)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            var temp = path + ".tmp";
            File.WriteAllText(temp, JsonSerializer.Serialize(settings.Sanitize(), Options));
            File.Move(temp, path, overwrite: true); // never leaves a half-written file
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            log.Error("Settings could not be saved.", e);
            return false;
        }
    }

    private void TryPreserveCorruptFile()
    {
        try { File.Copy(path, path + ".bad", overwrite: true); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            log.Error("Could not copy the invalid settings file.", e);
        }
    }
}
