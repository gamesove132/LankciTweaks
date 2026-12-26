namespace LankciTweaks.Backup;

/// <summary>The value of one setting before LankciTweaks first changed it.</summary>
public sealed record BackupEntry
{
    public required string SettingId { get; init; }
    public required bool Existed { get; init; }
    public int OriginalValue { get; init; }
    /// <summary>What LankciTweaks last wrote. Null once restored.</summary>
    public int? AppliedValue { get; init; }
    public required DateTime CreatedUtc { get; init; }
    public required DateTime ModifiedUtc { get; init; }
    public required string WindowsVersion { get; init; }
}

public sealed record HistoryRecord(
    DateTime TimeUtc, string SettingId, string Action, string Before, string After, bool Success, string WindowsVersion);

public sealed class BackupDocument
{
    public const int CurrentSchema = 1;
    public int SchemaVersion { get; set; }
    public List<BackupEntry> Entries { get; set; } = [];
    public List<HistoryRecord> History { get; set; } = [];
}

public enum BackupState
{
    /// <summary>Current value equals the original.</summary>
    Original,
    /// <summary>Current value is the one LankciTweaks wrote.</summary>
    Applied,
    ChangedOutside,
    Missing,
    Unreadable
}
