using LankciTweaks.Models;

namespace LankciTweaks.WindowsIntegration;

/// <summary>Build numbers known to this release (checked December 2026).</summary>
public static class WindowsBuildCatalog
{
    public const int Windows10_22H2 = 19045;
    public const int FirstWindows11 = 22000;

    private static readonly Dictionary<int, string> Windows11 = new()
    {
        [22000] = "21H2", [22621] = "22H2", [22631] = "23H2", [26100] = "24H2",
        [26200] = "25H2", [26300] = "26H2", [28000] = "26H1"
    };

    public static (WindowsFamily Family, SupportLevel Support) Classify(int major, int build, bool isServer)
    {
        if (major != 10) return (WindowsFamily.Unknown, SupportLevel.Unsupported);
        var family = build >= FirstWindows11 ? WindowsFamily.Windows11 : WindowsFamily.Windows10;
        if (isServer) return (family, SupportLevel.Unsupported);
        if (family == WindowsFamily.Windows10)
            return (family, build == Windows10_22H2 ? SupportLevel.Supported : SupportLevel.Unsupported);
        return (family, Windows11.ContainsKey(build) ? SupportLevel.Supported : SupportLevel.Untested);
    }

    public static string? VersionName(int build) =>
        build == Windows10_22H2 ? "22H2" : Windows11.GetValueOrDefault(build);
}
