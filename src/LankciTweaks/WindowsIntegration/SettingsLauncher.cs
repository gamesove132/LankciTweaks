using System.ComponentModel;
using System.Diagnostics;
using LankciTweaks.Services;

namespace LankciTweaks.WindowsIntegration;

public sealed class SettingsLauncher(ILogService log) : ISettingsLauncher
{
    public bool Open(string uri)
    {
        // Only the documented ms-settings: scheme is ever launched.
        if (!uri.StartsWith("ms-settings:", StringComparison.Ordinal)) return false;
        try
        {
            Process.Start(new ProcessStartInfo(uri) { UseShellExecute = true })?.Dispose();
            return true;
        }
        catch (Exception e) when (e is Win32Exception or InvalidOperationException)
        {
            log.Error("Could not open Windows Settings.", e);
            return false;
        }
    }
}
