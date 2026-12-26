using System.Text.Json;
using LankciTweaks.Services;

namespace LankciTweaks.Backup;

public sealed class BackupUnavailableException(string message, Exception? inner = null) : Exception(message, inner);

public interface IBackupStore
{
    BackupDocument Load();
    void Save(BackupDocument document);
}

/// <summary>
/// Fails closed. A damaged or missing-but-expected backup is never replaced by an empty one,
/// because the next change would then record an already modified value as "original".
/// </summary>
public sealed class JsonBackupStore(string path, ILogService log) : IBackupStore
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

    public BackupDocument Load()
    {
        try
        {
            if (!File.Exists(path))
            {
                if (File.Exists(path + ".bak"))
                    throw new BackupUnavailableException(
                        "The backup file is missing but a previous copy exists (backups.json.bak). Changes are disabled.");
                return new BackupDocument { SchemaVersion = BackupDocument.CurrentSchema };
            }

            var document = JsonSerializer.Deserialize<BackupDocument>(File.ReadAllText(path), Options);
            if (document is not { SchemaVersion: BackupDocument.CurrentSchema, Entries: not null, History: not null }
                || document.Entries.Any(e => e?.SettingId is null)
                || document.History.Any(h => h is null)
                || document.Entries.DistinctBy(e => e.SettingId).Count() != document.Entries.Count)
                throw new BackupUnavailableException("The backup file has unexpected content. Changes are disabled.");
            return document;
        }
        catch (Exception e) when (e is JsonException or IOException or UnauthorizedAccessException)
        {
            log.Error("Backup could not be read.", e);
            throw new BackupUnavailableException("The backup file cannot be read. Changes are disabled.", e);
        }
    }

    public void Save(BackupDocument document)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            var temp = path + ".tmp";
            using (var stream = new FileStream(temp, FileMode.Create, FileAccess.Write))
            {
                JsonSerializer.Serialize(stream, document, Options);
                stream.Flush(flushToDisk: true);
            }
            if (File.Exists(path)) File.Replace(temp, path, path + ".bak");
            else File.Move(temp, path);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            log.Error("Backup could not be saved.", e);
            throw new BackupUnavailableException("The backup could not be saved.", e);
        }
    }
}
