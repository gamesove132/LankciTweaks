using System.Runtime.InteropServices;
using System.Windows.Controls;
using System.Windows.Interop;
using static LankciTweaks.Localization.Loc;

namespace LankciTweaks.WindowsIntegration;

public sealed class TrayIcon : IDisposable
{
    private const int Callback = 0x8001;
    private readonly HwndSource _window = new(new HwndSourceParameters("LankciTweaks.Tray") { WindowStyle = 0 });
    private readonly int _taskbarCreated = RegisterWindowMessage("TaskbarCreated");
    private readonly Action _open, _menu, _exit;
    private bool _visible;

    public TrayIcon(Action open, Action menu, Action exit)
    {
        (_open, _menu, _exit) = (open, menu, exit);
        _window.AddHook(Message);
    }

    public void Show(bool visible)
    {
        if (visible == _visible) return;
        var data = Data();
        if (visible) Shell_NotifyIcon(0, ref data);
        else Shell_NotifyIcon(2, ref data);
        _visible = visible;
    }

    private NotifyData Data() => new()
    {
        Size = Marshal.SizeOf<NotifyData>(),
        Window = _window.Handle,
        Id = 1,
        Flags = 1 | 2 | 4,
        CallbackMessage = Callback,
        Icon = LoadIcon(IntPtr.Zero, 32512),
        Tip = "LankciTweaks"
    };

    private IntPtr Message(IntPtr window, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (message == _taskbarCreated && _visible) // Explorer restarted
        {
            var data = Data();
            Shell_NotifyIcon(0, ref data);
        }
        if (message != Callback) return IntPtr.Zero;

        if (lParam.ToInt64() == 0x202) _open();
        else if (lParam.ToInt64() == 0x205)
        {
            var menu = new ContextMenu();
            foreach (var (text, action) in new[] { (T("app.open"), _open), (T("sm.open"), _menu), (T("app.exit"), _exit) })
            {
                var item = new MenuItem { Header = text };
                item.Click += (_, _) => action();
                menu.Items.Add(item);
            }
            SetForegroundWindow(_window.Handle); // lets the menu close on an outside click
            menu.IsOpen = true;
        }
        handled = true;
        return IntPtr.Zero;
    }

    public void Dispose()
    {
        Show(false);
        _window.Dispose();
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct NotifyData
    {
        public int Size;
        public IntPtr Window;
        public int Id, Flags, CallbackMessage;
        public IntPtr Icon;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string Tip;
        public int State, StateMask;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] public string Info;
        public int Version;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)] public string InfoTitle;
        public int InfoFlags;
        public Guid Item;
        public IntPtr BalloonIcon;
    }

    [DllImport("shell32.dll", EntryPoint = "Shell_NotifyIconW", CharSet = CharSet.Unicode)]
    private static extern bool Shell_NotifyIcon(int message, ref NotifyData data);
    [DllImport("user32.dll", EntryPoint = "LoadIconW")] private static extern IntPtr LoadIcon(IntPtr module, IntPtr name);
    [DllImport("user32.dll", EntryPoint = "RegisterWindowMessageW", CharSet = CharSet.Unicode)]
    private static extern int RegisterWindowMessage(string name);
    [DllImport("user32.dll")] private static extern bool SetForegroundWindow(IntPtr window);
}
