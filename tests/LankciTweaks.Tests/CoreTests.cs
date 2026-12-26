using LankciTweaks.Backup;
using LankciTweaks.Core;
using LankciTweaks.Models;
using LankciTweaks.Services;
using LankciTweaks.ViewModels;
using LankciTweaks.WindowsIntegration;
using Xunit;

namespace LankciTweaks.Tests;

file sealed class FakeRegistry : IRegistryReader
{
    public Dictionary<string, object> Values { get; } = [];
    public object? GetValue(RegistryRoot root, string key, string name) => Values.GetValueOrDefault(name);
}

file sealed record FakeEnvironment(Version OsVersion, string Architecture = "x64") : ISystemEnvironment;

file sealed class FakeLauncher : ISettingsLauncher
{
    public bool Open(string uri) => false;
}

public sealed class CoreTests : IDisposable
{
    private readonly string _dir = Directory.CreateTempSubdirectory("lankci").FullName;
    public void Dispose() => Directory.Delete(_dir, true);

    [Theory]
    [InlineData(19045, false, WindowsFamily.Windows10, SupportLevel.Supported)]
    [InlineData(19044, false, WindowsFamily.Windows10, SupportLevel.Unsupported)]
    [InlineData(22000, false, WindowsFamily.Windows11, SupportLevel.Supported)]
    [InlineData(26100, false, WindowsFamily.Windows11, SupportLevel.Supported)]
    [InlineData(26300, false, WindowsFamily.Windows11, SupportLevel.Supported)]
    [InlineData(28000, false, WindowsFamily.Windows11, SupportLevel.Supported)]
    [InlineData(99999, false, WindowsFamily.Windows11, SupportLevel.Untested)]
    [InlineData(26100, true, WindowsFamily.Windows11, SupportLevel.Unsupported)]
    public void Classifies_builds(int build, bool server, WindowsFamily family, SupportLevel support) =>
        Assert.Equal((family, support), WindowsBuildCatalog.Classify(10, build, server));

    [Fact]
    public void Ignores_misleading_product_name_and_reads_revision()
    {
        var registry = new FakeRegistry();
        registry.Values["ProductName"] = "Windows 10 Pro";
        registry.Values["UBR"] = 1234;
        var info = new WindowsVersionService(registry, new FakeEnvironment(new Version(10, 0, 26100))).Detect();
        Assert.Equal("Windows 11", info.ProductName);
        Assert.Equal("26100.1234", info.BuildText);
        Assert.Equal("24H2", info.DisplayVersion);
    }

    [Fact]
    public void Detects_theme_and_missing_values()
    {
        var registry = new FakeRegistry();
        registry.Values["AppsUseLightTheme"] = 0;
        var theme = new ThemeDetectionService(registry).Detect();
        Assert.Equal(new ThemeInfo(ColorMode.Dark, ColorMode.Unknown, null), theme);
    }

    [Fact]
    public void Settings_round_trip_and_clamp()
    {
        var store = new JsonSettingsStore(Path.Combine(_dir, "s.json"), Logger());
        Assert.True(store.Save(new AppSettings { WindowWidth = 5, LastPage = "taskbar" }));
        var loaded = store.Load();
        Assert.Equal(640, loaded.WindowWidth);
        Assert.Equal("taskbar", loaded.LastPage);
    }

    [Fact]
    public void Corrupt_settings_are_preserved_and_defaults_used()
    {
        var path = Path.Combine(_dir, "s.json");
        File.WriteAllText(path, "{ not json");
        var loaded = new JsonSettingsStore(path, Logger()).Load();
        Assert.Equal("dashboard", loaded.LastPage);
        Assert.Equal("{ not json", File.ReadAllText(path + ".bad"));
    }

    [Fact]
    public void Log_removes_user_data()
    {
        var log = new FileLogger(Path.Combine(_dir, "a.log"), @"C:\Users\Maria", "Maria");
        Assert.Equal(@"%USERPROFILE%\x %USERNAME%", log.Redact(@"C:\Users\Maria\x maria"));
        log.Error("failed", new InvalidOperationException("secret-value"));
        Assert.DoesNotContain("secret-value", File.ReadAllText(Path.Combine(_dir, "a.log")));
    }

    [Fact]
    public void Pages_are_created_lazily_and_cached()
    {
        var created = new List<string>();
        var main = new MainViewModel(id => { created.Add(id); return Page(id); }, "no-such-page");
        Assert.Equal(new List<string> { "dashboard" }, created);
        main.Navigate("taskbar");
        main.Navigate("dashboard");
        main.Navigate("taskbar");
        main.Navigate("bogus");
        Assert.Equal(new List<string> { "dashboard", "taskbar" }, created);
        Assert.Equal("taskbar", main.SelectedItem.Id);
    }

    [Fact]
    public void Dashboard_refreshes_theme_and_reports_launch_failure()
    {
        var registry = new FakeRegistry();
        var environment = new FakeEnvironment(new Version(10, 0, 19045));
        var dashboard = new DashboardViewModel(
            new WindowsVersionService(registry, environment), new ThemeDetectionService(registry),
            new FakeLauncher(),
            new SettingChangeService(new FakeUserRegistry(),
                new JsonBackupStore(Path.Combine(_dir, "b.json"), Logger()),
                new WindowsVersionService(registry, environment), new FakeNotifier(), Logger()),
            "0.1.0", _ => { });
        registry.Values["AppsUseLightTheme"] = 1;
        dashboard.Refresh();
        Assert.Equal("Apps: Light", dashboard.AppThemeText);
        dashboard.OpenWindowsSettingsCommand.Execute("ms-settings:taskbar");
        Assert.NotEmpty(dashboard.Message);
        Assert.Equal(0, dashboard.ActiveModuleCount);
    }

    private FileLogger Logger() => new(Path.Combine(_dir, "t.log"), "", "");

    private static ObservableObject Page(string id) =>
        new ModulePageViewModel(ModuleCatalog.All.FirstOrDefault(m => m.Id == id) ?? ModuleCatalog.All[0], new FakeLauncher());
}
