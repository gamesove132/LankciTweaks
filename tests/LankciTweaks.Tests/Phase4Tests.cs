using System.Globalization;
using System.Text.RegularExpressions;
using LankciTweaks.Backup;
using LankciTweaks.Compatibility;
using LankciTweaks.Localization;
using LankciTweaks.Models;
using LankciTweaks.Profiles;
using LankciTweaks.Services;
using LankciTweaks.StartMenu;
using LankciTweaks.Taskbar;
using LankciTweaks.ViewModels;
using LankciTweaks.WindowsIntegration;
using Xunit;

namespace LankciTweaks.Tests;

internal sealed class FakeCatalog : IAppCatalog
{
    public List<string> Launched = [];
    public Task<IReadOnlyList<AppEntry>> DiscoverAsync() => Task.FromResult<IReadOnlyList<AppEntry>>(
        [new("b", "Notepad"), new("a", "Calculator"), new("c", "Visual Studio Code"), new("a", "Duplicate"), new("", "x")]);
    public object? GetIcon(string id) => null;
    public bool Launch(string id) { Launched.Add(id); return true; }
}

internal sealed class FakePower : IPowerActions
{
    public List<PowerAction> Actions = [];
    public void Run(PowerAction action) => Actions.Add(action);
}

public sealed class Phase4Tests : IDisposable
{
    private readonly string _dir = Directory.CreateTempSubdirectory("lankci4").FullName;
    public void Dispose() => Directory.Delete(_dir, true);

    private ProfileService Profiles(FakeUserRegistry registry, int build = 19045) => new(
        Path.Combine(_dir, "profiles.json"),
        new SettingChangeService(registry, new JsonBackupStore(Path.Combine(_dir, "b.json"), new NullLog()),
            new FakeVersions(build), new FakeNotifier(), new NullLog()),
        new NullLog());

    [Fact]
    public async Task Discovered_apps_are_deduplicated_sorted_and_searchable()
    {
        var apps = AppList.Normalize(await new FakeCatalog().DiscoverAsync());
        Assert.Equal("Calculator,Notepad,Visual Studio Code", string.Join(",", apps.Select(a => a.Name)));
        Assert.Equal("Visual Studio Code", AppList.Search(apps, "stud")[0].Name);
        Assert.Equal("Notepad", AppList.Search(apps, "  NOTE ")[0].Name);
        Assert.Equal(0, AppList.Search(apps, "zzz").Count);
    }

    [Fact]
    public async Task Menu_pins_launches_and_confirms_power()
    {
        var settings = new AppSettings();
        settings.StartMenu.MaxPinned = 1;
        var catalog = new FakeCatalog();
        var power = new FakePower();
        var saves = 0;
        var menu = new MenuViewModel(catalog, settings, () => saves++, power, new FakeDialogs(false));
        await menu.LoadAsync();
        menu.ShowAll = true;
        menu.PinCommand.Execute(menu.Items[0]);
        menu.PinCommand.Execute(menu.Items[1]);
        Assert.Equal("a", string.Join(",", settings.StartMenu.Pinned));
        menu.LaunchCommand.Execute(menu.Items[1]);
        Assert.Equal("b", settings.StartMenu.Recent[0]);
        menu.PowerCommand.Execute(PowerAction.ShutDown);
        menu.PowerCommand.Execute(PowerAction.Lock);
        Assert.Equal("Lock", string.Join(",", power.Actions));
        menu.PinCommand.Execute(menu.Items[0]);
        Assert.Equal(0, settings.StartMenu.Pinned.Count);
        Assert.True(saves >= 3);
    }

    [Fact]
    public void Pins_and_menu_settings_survive_reload_and_are_clamped()
    {
        var store = new JsonSettingsStore(Path.Combine(_dir, "s.json"), new NullLog());
        var settings = new AppSettings { Language = "uk" };
        settings.StartMenu.Pinned.Add("a");
        settings.StartMenu.Width = 99999;
        settings.StartMenu.Background = "red";
        store.Save(settings);
        var loaded = store.Load();
        Assert.Equal("a", loaded.StartMenu.Pinned[0]);
        Assert.Equal(1100d, loaded.StartMenu.Width);
        Assert.Equal("", loaded.StartMenu.Background);
        Assert.Equal("uk", loaded.Language);
    }

    [Fact]
    public void Profiles_save_load_export_import_and_reset()
    {
        var registry = new FakeUserRegistry();
        var profiles = Profiles(registry);
        var mine = profiles.Capture("Mine", new TaskbarEffectSettings { Center = true, ApplyOnStartup = true });
        Assert.False(mine.Settings.ContainsKey(SettingCatalog.TaskbarAlignment));
        profiles.SaveUser(mine);
        var file = Path.Combine(_dir, "out.json");
        profiles.Export(mine, file);
        profiles.Delete("Mine");
        var imported = profiles.Import(file);
        Assert.False(imported.Effects.ApplyOnStartup);
        Assert.Equal(5, profiles.All().Count);
        profiles.Delete("Mine");
        profiles.Delete(ProfileService.Custom);
        Assert.Equal(4, profiles.All().Count);
    }

    [Theory]
    [InlineData("{\"Name\":\"x\",\"Settings\":{\"evil.key\":1}}")]
    [InlineData("{\"Name\":\"x\",\"Settings\":{\"taskbar.search\":99}}")]
    [InlineData("{\"Name\":\"\"}")]
    [InlineData("null")]
    public void Unsafe_profiles_are_rejected(string json)
    {
        var file = Path.Combine(_dir, "bad.json");
        File.WriteAllText(file, json);
        var rejected = false;
        try { Profiles(new FakeUserRegistry()).Import(file); }
        catch (InvalidDataException) { rejected = true; }
        Assert.True(rejected);
    }

    [Fact]
    public void Applying_a_profile_skips_incompatible_settings_and_backs_up_the_rest()
    {
        var registry = new FakeUserRegistry();
        var result = Profiles(registry).Apply(ProfileService.BuiltIn("Minimal"));
        Assert.Equal(3, result.Applied);
        var windows11 = Profiles(new FakeUserRegistry(), 26100).Apply(ProfileService.BuiltIn("Minimal"));
        Assert.Equal(2, windows11.Skipped);
        Assert.True(File.Exists(Path.Combine(_dir, "b.json")));
    }

    [Theory]
    [InlineData(19045, true)]
    [InlineData(26100, false)]
    public void Taskbar_effects_are_Windows_10_only(int build, bool allowed) =>
        Assert.Equal(allowed, CompatibilityService.TaskbarEffects(new FakeVersions(build).Detect()).CanApply);

    [Fact]
    public void Centering_stays_inside_the_container()
    {
        Assert.Equal(560, TaskbarLayout.CenteredX(0, 1920, 200, 1400, 400));
        Assert.Equal(0, TaskbarLayout.CenteredX(0, 1920, 900, 800, 400));
        Assert.Equal(100, TaskbarLayout.CenteredX(0, 1920, 200, 700, 600));
    }

    [Fact]
    public void Every_language_has_every_text_with_the_same_placeholders()
    {
        static string Holes(string s) => string.Join("", Regex.Matches(s, @"\{\d\}").Select(m => m.Value).Order());
        var english = Loc.Read("en");
        Assert.True(english.Count > 180);
        foreach (var (code, _) in Loc.Languages)
        {
            var texts = Loc.Read(code);
            Assert.Equal(english.Count, texts.Count);
            foreach (var (key, text) in english)
                Assert.Equal(key + Holes(text), key + Holes(texts[key]));
        }
    }

    [Fact]
    public void Language_switches_detects_and_falls_back()
    {
        var loc = new Loc();
        var changes = 0;
        loc.Changed += (_, _) => changes++;
        loc.SetLanguage("uk");
        Assert.Equal("Налаштування", loc["nav.settings"]);
        loc.SetLanguage(Loc.Auto, new CultureInfo("de-AT"));
        Assert.Equal("de", loc.Code);
        loc.SetLanguage(Loc.Auto, new CultureInfo("ja-JP"));
        Assert.Equal("Settings", loc["nav.settings"]);
        Assert.Equal("no.such.key", loc["no.such.key"]);
        Assert.Equal(3, changes);
    }

    [Fact]
    public void Settings_page_applies_and_returns_to_the_previous_language()
    {
        var settings = new AppSettings { Language = "en" };
        var loc = new Loc(); // not the shared instance: tests run in parallel
        var page = new AppSettingsViewModel(settings, () => { }, loc, () => { });
        page.Selected = page.Languages.First(l => l.Value == "pl");
        page.ApplyCommand.Execute(null);
        Assert.Equal("pl", loc.Code);
        page.PreviousCommand.Execute(null);
        Assert.Equal("en", settings.Language);
    }
}
