using System.Runtime.InteropServices;

namespace LankciTweaks.WindowsIntegration;

/// <summary>Broadcasts WM_SETTINGCHANGE with the documented SendMessageTimeout function.</summary>
public sealed class SystemNotifier : ISystemNotifier
{
    private const int HwndBroadcast = 0xFFFF;
    private const uint WmSettingChange = 0x001A;
    private const uint SmtoAbortIfHung = 0x0002;

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr SendMessageTimeout(
        IntPtr window, uint message, IntPtr wParam, string lParam, uint flags, uint timeout, out IntPtr result);

    public void Notify(ChangeArea area)
    {
        // The area strings are conventions Windows components listen for, not a documented contract.
        var name = area == ChangeArea.Taskbar ? "TraySettings" : "ImmersiveColorSet";
        // A broadcast can take seconds if windows are slow, so it runs off the calling thread.
        Task.Run(() => SendMessageTimeout(
            HwndBroadcast, WmSettingChange, IntPtr.Zero, name, SmtoAbortIfHung, 500, out _));
    }
}
