using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using LankciTweaks.Services;
using LankciTweaks.StartMenu;

namespace LankciTweaks.WindowsIntegration;

/// <summary>Lists the Windows "Applications" folder (desktop and Store apps) and loads their icons.</summary>
public sealed class AppCatalog(ILogService log) : IAppCatalog
{
    private const string Folder = "shell:AppsFolder";
    private readonly Dictionary<string, object?> _icons = [];

    public Task<IReadOnlyList<AppEntry>> DiscoverAsync()
    {
        var done = new TaskCompletionSource<IReadOnlyList<AppEntry>>();
        var thread = new Thread(() =>
        {
            try { done.SetResult(Discover()); }
            catch (Exception e)
            {
                log.Error("Application discovery failed.", e);
                done.SetResult([]);
            }
        }) { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA); // shell automation requires it
        thread.Start();
        return done.Task;
    }

    private IReadOnlyList<AppEntry> Discover()
    {
        var apps = new List<AppEntry>();
        try
        {
            var type = Type.GetTypeFromProgID("Shell.Application") ?? throw new COMException("Shell unavailable");
            dynamic shell = Activator.CreateInstance(type)!;
            dynamic folder = shell.NameSpace(Folder);
            foreach (dynamic item in folder.Items())
                apps.Add(new AppEntry((string)item.Path, (string)item.Name));
        }
        catch (Exception e)
        {
            log.Error("The Applications folder could not be read; using Start Menu shortcuts.", e);
        }
        if (apps.Count > 0) return apps;

        var options = new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true };
        foreach (var special in new[] { Environment.SpecialFolder.CommonPrograms, Environment.SpecialFolder.Programs })
        {
            var root = Environment.GetFolderPath(special);
            if (Directory.Exists(root))
                apps.AddRange(Directory.EnumerateFiles(root, "*.lnk", options)
                    .Select(f => new AppEntry(f, Path.GetFileNameWithoutExtension(f))));
        }
        return apps;
    }

    private static bool IsShortcut(string id) =>
        id.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase) && File.Exists(id);

    public bool Launch(string id)
    {
        try
        {
            var start = IsShortcut(id)
                ? new ProcessStartInfo(id) { UseShellExecute = true }
                : new ProcessStartInfo(Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe"),
                    $"\"{Folder}\\{id}\"");
            Process.Start(start)?.Dispose();
            return true;
        }
        catch (Exception e) when (e is Win32Exception or InvalidOperationException or IOException)
        {
            log.Error("An application could not be started.", e);
            return false;
        }
    }

    public object? GetIcon(string id)
    {
        if (_icons.TryGetValue(id, out var cached)) return cached;
        object? icon = null;
        try { icon = LoadIcon(IsShortcut(id) ? id : $"{Folder}\\{id}"); }
        catch (Exception e) when (e is COMException or ArgumentException or IOException or InvalidCastException)
        {
            log.Error("An icon could not be loaded.", e);
        }
        return _icons[id] = icon;
    }

    private static BitmapSource? LoadIcon(string parsingName)
    {
        var iid = typeof(IShellItemImageFactory).GUID;
        if (SHCreateItemFromParsingName(parsingName, IntPtr.Zero, ref iid, out var factory) != 0) return null;
        var bitmap = IntPtr.Zero;
        var screen = IntPtr.Zero;
        try
        {
            const int bigger = 0x1, iconOnly = 0x4;
            if (factory.GetImage(new Size { Width = 64, Height = 64 }, bigger | iconOnly, out bitmap) != 0) return null;
            if (GetObject(bitmap, Marshal.SizeOf<Bitmap>(), out var info) == 0) return null;

            int width = info.Width, height = Math.Abs(info.Height);
            var header = new BitmapInfo { Size = 40, Width = width, Height = -height, Planes = 1, BitCount = 32 };
            var pixels = new byte[width * height * 4];
            screen = GetDC(IntPtr.Zero);
            if (GetDIBits(screen, bitmap, 0, (uint)height, pixels, ref header, 0) == 0) return null;

            // Some old icons carry no alpha channel at all.
            var transparent = true;
            for (var i = 3; i < pixels.Length && transparent; i += 4) transparent = pixels[i] == 0;
            if (transparent)
                for (var i = 3; i < pixels.Length; i += 4) pixels[i] = 255;

            var source = BitmapSource.Create(width, height, 96, 96, PixelFormats.Pbgra32, null, pixels, width * 4);
            source.Freeze();
            return source;
        }
        finally
        {
            if (screen != IntPtr.Zero) ReleaseDC(IntPtr.Zero, screen);
            if (bitmap != IntPtr.Zero) DeleteObject(bitmap);
            Marshal.ReleaseComObject(factory);
        }
    }

    [ComImport, Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IShellItemImageFactory
    {
        [PreserveSig] int GetImage(Size size, int flags, out IntPtr bitmap);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Size { public int Width, Height; }

    [StructLayout(LayoutKind.Sequential)]
    private struct Bitmap
    {
        public int Type, Width, Height, WidthBytes;
        public ushort Planes, BitsPixel;
        public IntPtr Bits;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct BitmapInfo
    {
        public int Size, Width, Height;
        public ushort Planes, BitCount;
        public uint Compression, SizeImage;
        public int XPelsPerMeter, YPelsPerMeter;
        public uint ClrUsed, ClrImportant, Color0, Color1, Color2;
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern int SHCreateItemFromParsingName(
        string path, IntPtr context, ref Guid iid, out IShellItemImageFactory item);
    [DllImport("gdi32.dll", EntryPoint = "GetObjectW")]
    private static extern int GetObject(IntPtr handle, int size, out Bitmap info);
    [DllImport("gdi32.dll")]
    private static extern int GetDIBits(IntPtr dc, IntPtr bitmap, uint start, uint lines, byte[] bits, ref BitmapInfo info, uint usage);
    [DllImport("gdi32.dll")] private static extern bool DeleteObject(IntPtr handle);
    [DllImport("user32.dll")] private static extern IntPtr GetDC(IntPtr window);
    [DllImport("user32.dll")] private static extern int ReleaseDC(IntPtr window, IntPtr dc);
}
