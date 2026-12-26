using LankciTweaks.Models;

using static LankciTweaks.Localization.Loc;

namespace LankciTweaks.Compatibility;

public sealed record CompatibilityResult(SupportLevel Level, string Reason)
{
    public bool CanApply => Level == SupportLevel.Supported;
}

public static class CompatibilityService
{
    public static CompatibilityResult Evaluate(SettingDefinition setting, WindowsInfo windows) =>
        Evaluate(windows, setting.OnWindows10, setting.OnWindows11);

    /// <summary>Experimental centering, background effects and the own button: Windows 10 only.</summary>
    public static CompatibilityResult TaskbarEffects(WindowsInfo windows) => Evaluate(windows, true, false);

    private static CompatibilityResult Evaluate(WindowsInfo windows, bool on10, bool on11)
    {
        if (windows.Support == SupportLevel.Unsupported || windows.Family == WindowsFamily.Unknown)
            return new(SupportLevel.Unsupported, T("os.unsupported"));
        if (!(windows.Family == WindowsFamily.Windows10 ? on10 : on11))
            return new(SupportLevel.Unsupported, T("os.notHere", windows.ProductName));
        return windows.Support == SupportLevel.Untested
            ? new(SupportLevel.Untested, T("os.untested"))
            : new(SupportLevel.Supported, T("os.allowed", windows.Build));
    }
}
