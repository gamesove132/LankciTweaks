using LankciTweaks.Models;

namespace LankciTweaks.Compatibility;

public sealed record CompatibilityResult(SupportLevel Level, string Reason)
{
    public bool CanApply => Level == SupportLevel.Supported;
}

public static class CompatibilityService
{
    public static CompatibilityResult Evaluate(SettingDefinition setting, WindowsInfo windows)
    {
        if (windows.Support == SupportLevel.Unsupported || windows.Family == WindowsFamily.Unknown)
            return new(SupportLevel.Unsupported, "This Windows version or edition is not supported.");

        var familyOk = windows.Family == WindowsFamily.Windows10 ? setting.OnWindows10 : setting.OnWindows11;
        if (!familyOk)
            return new(SupportLevel.Unsupported, $"Not available on {windows.ProductName}.");

        return windows.Support == SupportLevel.Untested
            ? new(SupportLevel.Untested, $"Build {windows.Build} is untested, so changes are disabled.")
            : new(SupportLevel.Supported, $"Allowed on {windows.ProductName} build {windows.Build}.");
    }
}
