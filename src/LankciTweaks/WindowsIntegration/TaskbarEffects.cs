using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using LankciTweaks.Compatibility;
using LankciTweaks.Models;
using LankciTweaks.Services;
using LankciTweaks.Taskbar;

namespace LankciTweaks.WindowsIntegration;

/// <summary>
/// EXPERIMENTAL, Windows 10 only. Uses undocumented window class names and SetWindowCompositionAttribute
/// from outside Explorer: no injection, no memory access. Everything is undone when turned off.
/// The timer runs only while an effect is active.
/// </summary>
public sealed class TaskbarEffects : ITaskbarEffectsHost, IDisposable
{
    private readonly AppSettings _settings;
    private readonly Func<bool> _allowed;
    private readonly IAccentColorProvider _accent;
    private readonly ISystemNotifier _notifier;
    private readonly ILogService _log;
    private readonly Action _openMenu;
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(700) };
    private Window? _button;
    private bool _styled, _moved, _busy;

    public TaskbarEffects(AppSettings settings, Func<bool> allowed, IAccentColorProvider accent,
        ISystemNotifier notifier, ILogService log, Action openMenu)
    {
        (_settings, _allowed, _accent, _notifier, _log, _openMenu) = (settings, allowed, accent, notifier, log, openMenu);
        _timer.Tick += async (_, _) => await Tick();
    }

    private bool Active => _settings.Effects.AnyActive && _allowed();

    public async void Update()
    {
        if (!Active)
        {
            Restore();
            return;
        }
        _timer.Start();
        await Tick();
    }

    private async Task Tick()
    {
        if (_busy || !Active) return;
        _busy = true;
        try
        {
            var effects = _settings.Effects;
            if (effects.Style != TaskbarStyle.Standard) ApplyStyle(effects);
            else if (_styled) RemoveStyle();

            if (effects.Center || effects.OwnButton) await Arrange();
            else
            {
                ResetIcons();
                _button?.Hide();
            }
        }
        catch (Exception e)
        {
            // Explorer can restart or change between two calls; try again on the next tick.
            _log.Error("Taskbar effect failed.", e);
        }
        finally { _busy = false; }
    }

    private static IEnumerable<IntPtr> Taskbars()
    {
        var main = FindWindow("Shell_TrayWnd", null);
        if (main != IntPtr.Zero) yield return main;
        for (var w = FindWindowEx(IntPtr.Zero, IntPtr.Zero, "Shell_SecondaryTrayWnd", null); w != IntPtr.Zero;
             w = FindWindowEx(IntPtr.Zero, w, "Shell_SecondaryTrayWnd", null))
            yield return w;
    }

    private static (IntPtr Tray, IntPtr Container, IntPtr List) Icons()
    {
        var tray = FindWindow("Shell_TrayWnd", null);
        var rebar = tray == IntPtr.Zero ? IntPtr.Zero : FindWindowEx(tray, IntPtr.Zero, "ReBarWindow32", null);
        var container = rebar == IntPtr.Zero ? IntPtr.Zero : FindWindowEx(rebar, IntPtr.Zero, "MSTaskSwWClass", null);
        var list = container == IntPtr.Zero ? IntPtr.Zero : FindWindowEx(container, IntPtr.Zero, "MSTaskListWClass", null);
        return (tray, container, list);
    }

    private static int MeasureIcons(IntPtr list)
    {
        double left = double.MaxValue, right = double.MinValue;
        var buttons = AutomationElement.FromHandle(list)
            .FindAll(TreeScope.Children, System.Windows.Automation.Condition.TrueCondition);
        foreach (AutomationElement button in buttons)
        {
            var r = button.Current.BoundingRectangle;
            if (r.IsEmpty || r.Width <= 0) continue;
            left = Math.Min(left, r.Left);
            right = Math.Max(right, r.Right);
        }
        return right > left ? (int)(right - left) : 0;
    }

    private async Task Arrange()
    {
        var (tray, container, list) = Icons();
        if (list == IntPtr.Zero) return;
        var width = await Task.Run(() => MeasureIcons(list)); // UI Automation can be slow
        if (!Active) return;

        GetWindowRect(tray, out var bar);
        GetWindowRect(container, out var box);
        var height = bar.Bottom - bar.Top;
        if (height > bar.Right - bar.Left) // vertical taskbars are not supported
        {
            ResetIcons();
            _button?.Hide();
            return;
        }

        var effects = _settings.Effects;
        var button = effects.OwnButton ? height : 0;
        var start = effects.Center
            ? TaskbarLayout.CenteredX(bar.Left, bar.Right - bar.Left, box.Left, box.Right - box.Left, width + button)
            : 0;
        MoveIcons(list, start + button);
        _moved = true;

        if (effects.OwnButton && !IsHidden(bar)) ShowButton(box.Left + start, bar.Top, height);
        else _button?.Hide();
    }

    private static void MoveIcons(IntPtr list, int x) =>
        // NOSIZE | NOZORDER | NOACTIVATE | ASYNCWINDOWPOS
        SetWindowPos(list, IntPtr.Zero, x, 0, 0, 0, 0x0001 | 0x0004 | 0x0010 | 0x4000);

    private void ResetIcons()
    {
        if (!_moved) return;
        var (_, _, list) = Icons();
        if (list != IntPtr.Zero) MoveIcons(list, 0);
        _moved = false;
    }

    /// <summary>Hide the button for auto-hidden taskbars and full-screen programs.</summary>
    private static bool IsHidden(Rect bar)
    {
        int width = GetSystemMetrics(0), height = GetSystemMetrics(1);
        if (bar.Top >= height - 4 || bar.Bottom <= 4) return true;
        var front = GetForegroundWindow();
        var name = new StringBuilder(64);
        GetClassName(front, name, name.Capacity);
        if (name.ToString() is "Progman" or "WorkerW" or "Shell_TrayWnd") return false;
        GetWindowRect(front, out var r);
        return r.Left <= 0 && r.Top <= 0 && r.Right >= width && r.Bottom >= height;
    }

    private void ShowButton(int x, int y, int size)
    {
        _button ??= CreateButton();
        if (!_button.IsVisible) _button.Show();
        // Physical pixels; re-asserted because the taskbar is topmost too.
        SetWindowPos(new WindowInteropHelper(_button).Handle, new IntPtr(-1), x, y, size, size, 0x0010 | 0x0040);
    }

    private Window CreateButton()
    {
        var icon = new System.Windows.Shapes.Path
        {
            Data = (Geometry)Application.Current.FindResource("Icon.Start"),
            Stroke = (Brush)Application.Current.FindResource("Brush.Accent"),
            StrokeThickness = 1.6,
            Width = 20,
            Height = 20,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        var window = new Window
        {
            Title = "LankciTweaks",
            WindowStyle = WindowStyle.None,
            ResizeMode = ResizeMode.NoResize,
            ShowInTaskbar = false,
            ShowActivated = false,
            Topmost = true,
            AllowsTransparency = true,
            // Almost invisible, but still clickable.
            Background = new SolidColorBrush(Color.FromArgb(2, 0, 0, 0)),
            Content = icon
        };
        window.SourceInitialized += (_, _) =>
        {
            var handle = new WindowInteropHelper(window).Handle;
            // NOACTIVATE | TOOLWINDOW
            SetWindowLong(handle, -20, GetWindowLong(handle, -20) | 0x08000000 | 0x00000080);
        };
        window.MouseLeftButtonUp += (_, _) => _openMenu();
        return window;
    }

    private void ApplyStyle(TaskbarEffectSettings effects)
    {
        var hex = effects.Color.Length == 7 ? effects.Color : _accent.GetColorizationColor() ?? "#202020";
        var rgb = Convert.ToUInt32(hex[1..], 16);
        var bgr = ((rgb & 0xFF) << 16) | (rgb & 0xFF00) | (rgb >> 16);
        var (state, color) = effects.Style switch
        {
            TaskbarStyle.Transparent => (2, 0u),
            TaskbarStyle.Blurred => (3, 0u),
            _ => (2, ((uint)(effects.Opacity * 255) << 24) | bgr)
        };
        foreach (var bar in Taskbars()) SetAccent(bar, state, color);
        _styled = true;
    }

    private void RemoveStyle()
    {
        foreach (var bar in Taskbars()) SetAccent(bar, 0, 0);
        _notifier.Notify(ChangeArea.Appearance); // asks the taskbar to repaint
        _styled = false;
    }

    private static void SetAccent(IntPtr window, int state, uint color)
    {
        var policy = new AccentPolicy { State = state, Flags = 2, Color = color };
        var size = Marshal.SizeOf<AccentPolicy>();
        var memory = Marshal.AllocHGlobal(size);
        try
        {
            Marshal.StructureToPtr(policy, memory, false);
            var data = new CompositionData { Attribute = 19, Data = memory, Size = size };
            SetWindowCompositionAttribute(window, ref data);
        }
        finally { Marshal.FreeHGlobal(memory); }
    }

    /// <summary>Puts the taskbar back the way Windows draws it.</summary>
    public void Restore()
    {
        _timer.Stop();
        if (_styled) RemoveStyle();
        ResetIcons();
        _button?.Close();
        _button = null;
    }

    public void Dispose() => Restore();

    [StructLayout(LayoutKind.Sequential)] private struct Rect { public int Left, Top, Right, Bottom; }
    [StructLayout(LayoutKind.Sequential)] private struct AccentPolicy { public int State, Flags; public uint Color; public int Animation; }
    [StructLayout(LayoutKind.Sequential)] private struct CompositionData { public int Attribute; public IntPtr Data; public int Size; }

    [DllImport("user32.dll", EntryPoint = "FindWindowW", CharSet = CharSet.Unicode)]
    private static extern IntPtr FindWindow(string className, string? title);
    [DllImport("user32.dll", EntryPoint = "FindWindowExW", CharSet = CharSet.Unicode)]
    private static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string className, string? title);
    [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr window, out Rect rect);
    [DllImport("user32.dll")] private static extern bool SetWindowPos(IntPtr window, IntPtr after, int x, int y, int cx, int cy, uint flags);
    [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll", EntryPoint = "GetClassNameW", CharSet = CharSet.Unicode)]
    private static extern int GetClassName(IntPtr window, StringBuilder name, int max);
    [DllImport("user32.dll")] private static extern int GetSystemMetrics(int index);
    [DllImport("user32.dll", EntryPoint = "GetWindowLongW")] private static extern int GetWindowLong(IntPtr window, int index);
    [DllImport("user32.dll", EntryPoint = "SetWindowLongW")] private static extern int SetWindowLong(IntPtr window, int index, int value);
    [DllImport("user32.dll")] private static extern int SetWindowCompositionAttribute(IntPtr window, ref CompositionData data);
}
