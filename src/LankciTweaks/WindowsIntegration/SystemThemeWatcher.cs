using Microsoft.Win32;

namespace LankciTweaks.WindowsIntegration;

public sealed class SystemThemeWatcher : IDisposable
{
    private readonly Action _changed;

    public SystemThemeWatcher(Action changed)
    {
        _changed = changed;
        SystemEvents.UserPreferenceChanged += OnChanged;
    }

    private void OnChanged(object sender, UserPreferenceChangedEventArgs e)
    {
        if (e.Category is UserPreferenceCategory.General or UserPreferenceCategory.Color) _changed();
    }

    // SystemEvents is static: unsubscribe or the handler leaks.
    public void Dispose() => SystemEvents.UserPreferenceChanged -= OnChanged;
}
