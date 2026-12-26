namespace LankciTweaks.Models;

public sealed class AppSettings
{
    public const int CurrentSchema = 1;

    public int SchemaVersion { get; set; } = CurrentSchema;
    public double WindowWidth { get; set; } = 1040;
    public double WindowHeight { get; set; } = 680;
    public string LastPage { get; set; } = "dashboard";

    /// <summary>Replaces out-of-range or missing values with safe ones.</summary>
    public AppSettings Sanitize()
    {
        SchemaVersion = CurrentSchema;
        WindowWidth = double.IsFinite(WindowWidth) ? Math.Clamp(WindowWidth, 640, 7680) : 1040;
        WindowHeight = double.IsFinite(WindowHeight) ? Math.Clamp(WindowHeight, 480, 4320) : 680;
        LastPage = string.IsNullOrWhiteSpace(LastPage) ? "dashboard" : LastPage;
        return this;
    }
}
