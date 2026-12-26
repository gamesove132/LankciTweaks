using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using LankciTweaks.Services;
using LankciTweaks.StartMenu;

namespace LankciTweaks.WindowsIntegration;

public sealed class PowerActions(ILogService log) : IPowerActions
{
    [DllImport("user32.dll")] private static extern bool LockWorkStation();
    [DllImport("powrprof.dll")] private static extern bool SetSuspendState(bool hibernate, bool force, bool wakeDisabled);

    public void Run(PowerAction action)
    {
        try
        {
            switch (action)
            {
                case PowerAction.Lock: LockWorkStation(); break;
                case PowerAction.Sleep: SetSuspendState(false, false, false); break;
                case PowerAction.SignOut: Shutdown("/l"); break;
                case PowerAction.Restart: Shutdown("/r /t 0"); break;
                case PowerAction.ShutDown: Shutdown("/s /t 0"); break;
            }
        }
        catch (Exception e) when (e is Win32Exception or InvalidOperationException)
        {
            log.Error("A power action failed.", e);
        }
    }

    private static void Shutdown(string arguments) => Process.Start(
        new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "shutdown.exe"), arguments)
        {
            CreateNoWindow = true,
            UseShellExecute = false
        })?.Dispose();
}
