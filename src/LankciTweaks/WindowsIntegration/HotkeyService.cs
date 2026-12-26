using System.Runtime.InteropServices;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;

namespace LankciTweaks.WindowsIntegration;

/// <summary>
/// A configurable global shortcut (RegisterHotKey) and, optionally, the Windows key alone
/// (a low-level keyboard hook in this process; nothing is injected into other processes).
/// </summary>
public sealed class HotkeyService : IDisposable
{
    private const int Id = 0x4C54, WmHotkey = 0x0312, NoRepeat = 0x4000;
    private const byte MaskKey = 0xE8; // an unassigned virtual key
    private readonly HwndSource _window = new(new HwndSourceParameters("LankciTweaks.Hotkey") { WindowStyle = 0 });
    private readonly Action _pressed;
    private readonly HookProc _proc; // kept in a field so it is not garbage collected
    private IntPtr _hook;
    private bool _registered, _winDown, _solo;

    public HotkeyService(Action pressed)
    {
        _pressed = pressed;
        _proc = Hook;
        _window.AddHook(Message);
    }

    public bool Register(int modifiers, string keyName)
    {
        Unregister();
        if (!Enum.TryParse<Key>(keyName, out var key)) return false;
        _registered = RegisterHotKey(_window.Handle, Id, (uint)(modifiers | NoRepeat),
            (uint)KeyInterop.VirtualKeyFromKey(key));
        return _registered;
    }

    public void Unregister()
    {
        if (_registered) UnregisterHotKey(_window.Handle, Id);
        _registered = false;
    }

    public bool SetWindowsKey(bool enabled)
    {
        if (enabled && _hook == IntPtr.Zero)
        {
            _winDown = false;
            _hook = SetWindowsHookEx(13 /* WH_KEYBOARD_LL */, _proc, GetModuleHandle(null), 0);
            return _hook != IntPtr.Zero;
        }
        if (!enabled && _hook != IntPtr.Zero)
        {
            UnhookWindowsHookEx(_hook);
            _hook = IntPtr.Zero;
        }
        return true;
    }

    private IntPtr Message(IntPtr window, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (message == WmHotkey && wParam.ToInt32() == Id)
        {
            handled = true;
            _pressed();
        }
        return IntPtr.Zero;
    }

    private IntPtr Hook(int code, IntPtr wParam, IntPtr lParam)
    {
        if (code >= 0)
        {
            var key = Marshal.ReadInt32(lParam);
            var injected = (Marshal.ReadInt32(lParam, 8) & 0x10) != 0;
            var down = wParam.ToInt64() is 0x100 or 0x104;
            var isWin = key is 0x5B or 0x5C;
            if (!injected)
            {
                if (isWin && down)
                {
                    if (!_winDown) (_winDown, _solo) = (true, !IsDown(0x10) && !IsDown(0x11) && !IsDown(0x12));
                }
                else if (isWin)
                {
                    var solo = _winDown && _solo;
                    _winDown = false;
                    if (solo)
                    {
                        // Another key "between" down and up keeps the native menu closed.
                        keybd_event(MaskKey, 0, 0, UIntPtr.Zero);
                        keybd_event(MaskKey, 0, 2, UIntPtr.Zero);
                        keybd_event((byte)key, 0, 2 | 1, UIntPtr.Zero);
                        Dispatcher.CurrentDispatcher.BeginInvoke(_pressed);
                        return 1;
                    }
                }
                else if (down) _solo = false;
            }
        }
        return CallNextHookEx(_hook, code, wParam, lParam);
    }

    private static bool IsDown(int key) => (GetAsyncKeyState(key) & 0x8000) != 0;

    public void Dispose()
    {
        Unregister();
        SetWindowsKey(false);
        _window.Dispose();
    }

    private delegate IntPtr HookProc(int code, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll")] private static extern bool RegisterHotKey(IntPtr window, int id, uint modifiers, uint key);
    [DllImport("user32.dll")] private static extern bool UnregisterHotKey(IntPtr window, int id);
    [DllImport("user32.dll", EntryPoint = "SetWindowsHookExW")]
    private static extern IntPtr SetWindowsHookEx(int type, HookProc proc, IntPtr module, uint thread);
    [DllImport("user32.dll")] private static extern bool UnhookWindowsHookEx(IntPtr hook);
    [DllImport("user32.dll")] private static extern IntPtr CallNextHookEx(IntPtr hook, int code, IntPtr wParam, IntPtr lParam);
    [DllImport("user32.dll")] private static extern void keybd_event(byte key, byte scan, uint flags, UIntPtr extra);
    [DllImport("user32.dll")] private static extern short GetAsyncKeyState(int key);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr GetModuleHandle(string? name);
}
