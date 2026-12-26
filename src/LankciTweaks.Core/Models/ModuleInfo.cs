namespace LankciTweaks.Models;

/// <param name="Phase">Development phase in which the module is delivered.</param>
public sealed record ModuleInfo(
    string Id,
    string Title,
    string IconKey,
    string Summary,
    int Phase,
    bool IsImplemented,
    IReadOnlyList<string> PlannedFeatures,
    string? WindowsSettingsUri = null)
{
    public string StatusText => IsImplemented ? "Available" : $"Not implemented (Phase {Phase})";
}
