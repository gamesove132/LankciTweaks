using System.Runtime.InteropServices;

namespace LankciTweaks.WindowsIntegration;

/// <summary>Reads the DWM colorization color with the documented DwmGetColorizationColor function.</summary>
public sealed class AccentColorProvider : IAccentColorProvider
{
    [DllImport("dwmapi.dll")]
    private static extern int DwmGetColorizationColor(out uint color, [MarshalAs(UnmanagedType.Bool)] out bool opaqueBlend);

    public string? GetColorizationColor()
    {
        try
        {
            return DwmGetColorizationColor(out var argb, out _) == 0 ? $"#{argb & 0xFFFFFF:X6}" : null;
        }
        catch (Exception e) when (e is DllNotFoundException or EntryPointNotFoundException)
        {
            return null;
        }
    }
}
