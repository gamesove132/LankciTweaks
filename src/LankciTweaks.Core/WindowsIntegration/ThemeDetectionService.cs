using LankciTweaks.Models;

namespace LankciTweaks.WindowsIntegration;

public interface IThemeDetectionService { ThemeInfo Detect(); }

public sealed class ThemeDetectionService(IRegistryReader registry) : IThemeDetectionService
{
    private const string Personalize = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";

    public ThemeInfo Detect() => new(
        Mode("AppsUseLightTheme"),
        Mode("SystemUsesLightTheme"),
        Read("EnableTransparency") is int t ? t != 0 : null);

    private ColorMode Mode(string name) => Read(name) switch
    {
        0 => ColorMode.Dark,
        int => ColorMode.Light,
        _ => ColorMode.Unknown
    };

    private object? Read(string name) => registry.GetValue(RegistryRoot.CurrentUser, Personalize, name);
}
