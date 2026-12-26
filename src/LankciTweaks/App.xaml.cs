using System.ComponentModel;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Threading;
using LankciTweaks.Backup;
using LankciTweaks.Compatibility;
using LankciTweaks.Core;
using LankciTweaks.Localization;
using LankciTweaks.Models;
using LankciTweaks.Profiles;
using LankciTweaks.Services;
using LankciTweaks.ViewModels;
using LankciTweaks.Views;
using LankciTweaks.WindowsIntegration;

namespace LankciTweaks;

public partial class App : Application, IStartMenuHost
{
    private const string ShowSignal = @"Local\Lankci.LankciTweaks.Show";

    private Mutex? _instance;
    private EventWaitHandle? _show;
    private SystemThemeWatcher? _watcher;
    private HotkeyService? _hotkeys;
    private TrayIcon? _tray;
    private TaskbarEffects? _effects;
    private MainWindow? _window;
    private MenuWindow? _menuWindow;
    private Func<MenuWindow>? _createMenu;
    private AppSettings? _settings;
    private Action? _save;
    private bool _exiting;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        ShutdownMode = ShutdownMode.OnExplicitShutdown;

        _instance = new Mutex(true, @"Local\Lankci.LankciTweaks", out var isFirst);
        _show = new EventWaitHandle(false, EventResetMode.AutoReset, ShowSignal);
        if (!isFirst)
        {
            _show.Set(); // ask the running copy to show its window
            Shutdown();
            return;
        }

        var data = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Lankci", "LankciTweaks");

        var log = new FileLogger(Path.Combine(data, "logs", "app.log"));
        DispatcherUnhandledException += (_, args) => OnUnhandled(log, args);

        var store = new JsonSettingsStore(Path.Combine(data, "settings.json"), log);
        var settings = _settings = store.Load();
        Action save = _save = () => store.Save(settings);
        var loc = Loc.Instance;
        loc.SetLanguage(settings.Language);

        var registry = new RegistryReader();
        var versions = new WindowsVersionService(registry, new SystemEnvironment());
        var themes = new ThemeDetectionService(registry);
        var launcher = new SettingsLauncher(log);
        var notifier = new SystemNotifier();
        var changes = new SettingChangeService(new UserRegistry(),
            new JsonBackupStore(Path.Combine(data, "backups.json"), log), versions, notifier, log);
        var profiles = new ProfileService(Path.Combine(data, "profiles.json"), changes, log);
        var notifications = new NotificationCenter();
        var dialogs = new DialogService();
        var accent = new AccentColorProvider();
        var catalog = new AppCatalog(log);
        var version = Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) ?? "unknown";

        var menu = new MenuViewModel(catalog, settings, save, new PowerActions(log), dialogs);
        _createMenu = () => new MenuWindow(menu, settings, themes, launcher);
        _effects = new TaskbarEffects(settings,
            () => CompatibilityService.TaskbarEffects(changes.Windows).CanApply,
            accent, notifier, log, ShowMenu);
        var effects = new EffectsHost(() =>
        {
            _effects.Update();
            UpdateTray();
        });

        MainViewModel? main = null;
        ObservableObject CreatePage(string id) => id switch
        {
            "dashboard" => new DashboardViewModel(
                versions, themes, launcher, changes, version, target => main!.Navigate(target)),
            "startmenu" => new StartMenuViewModel(settings, save, this, dialogs, notifications),
            "taskbar" => new SettingsPageViewModel("taskbar", Loc.T("nav.taskbar"), Loc.T("page.taskbar"),
                "ms-settings:taskbar", changes, dialogs, notifications, launcher,
                effects: new TaskbarEffectsViewModel(settings, save,
                    CompatibilityService.TaskbarEffects(changes.Windows), effects, dialogs, notifications)),
            "appearance" => new SettingsPageViewModel("appearance", Loc.T("nav.appearance"), Loc.T("page.appearance"),
                "ms-settings:personalization-colors", changes, dialogs, notifications, launcher,
                () => [Loc.T("page.color", accent.GetColorizationColor() ?? Loc.T("common.unknown"))],
                accent.GetColorizationColor),
            "themes" => new ThemesViewModel(profiles, settings, save,
                CompatibilityService.TaskbarEffects(changes.Windows), effects, dialogs, new FileDialogs(), notifications),
            "backup" => new BackupViewModel(changes, dialogs, notifications, () =>
            {
                settings.Effects.TurnOff();
                save();
                effects.Update();
            }),
            "settings" => new AppSettingsViewModel(settings, save, loc, ExitApp),
            _ => new ModulePageViewModel(ModuleCatalog.All.First(m => m.Id == id), launcher)
        };

        main = new MainViewModel(CreatePage, settings.LastPage);

        loc.Changed += (_, _) =>
        {
            notifications.DismissCommand.Execute(null);
            _menuWindow?.Close();
            _menuWindow = null;
            // Deferred: the page that triggered the change finishes its command first.
            Dispatcher.BeginInvoke(() => main.Rebuild());
        };

        // Event-driven theme refresh; no polling.
        _watcher = new SystemThemeWatcher(() => Dispatcher.BeginInvoke(() => main.RefreshPages()));

        var window = _window = new MainWindow
        {
            DataContext = main,
            Width = Math.Min(settings.WindowWidth, SystemParameters.WorkArea.Width),
            Height = Math.Min(settings.WindowHeight, SystemParameters.WorkArea.Height)
        };
        window.Notifications.DataContext = notifications;
        window.Closing += (_, args) => OnWindowClosing(window, main, args);
        window.Activated += (_, _) => main.RefreshPages();

        _hotkeys = new HotkeyService(ShowMenu);
        _tray = new TrayIcon(ShowWindow, ShowMenu, ExitApp);
        ThreadPool.RegisterWaitForSingleObject(_show,
            (_, _) => Dispatcher.BeginInvoke(() => ShowWindow()), null, Timeout.Infinite, false);

        window.Show();
        ApplyKeys();

        // Nothing is changed at startup unless the user asked for it.
        if (!settings.Effects.ApplyOnStartup) settings.Effects.TurnOff();
        effects.Update();
        log.Info($"Started version {version} on build {Environment.OSVersion.Version.Build}.");
    }

    public void ShowMenu()
    {
        if (_createMenu is null) return;
        (_menuWindow ??= _createMenu()).Toggle();
    }

    public bool ApplyKeys()
    {
        if (_hotkeys is null || _settings is null) return false;
        var menu = _settings.StartMenu;
        var ok = true;
        if (menu.HotkeyEnabled) ok = _hotkeys.Register(menu.Modifiers, menu.Key);
        else _hotkeys.Unregister();
        ok &= _hotkeys.SetWindowsKey(menu.UseWindowsKey);
        UpdateTray();
        return ok;
    }

    private bool NeedsBackground =>
        _settings is { KeepInTray: true } s &&
        (s.StartMenu.HotkeyEnabled || s.StartMenu.UseWindowsKey || s.Effects.AnyActive);

    private void UpdateTray() => _tray?.Show(NeedsBackground);

    private void ShowWindow()
    {
        if (_window is null) return;
        _window.Show();
        if (_window.WindowState == WindowState.Minimized) _window.WindowState = WindowState.Normal;
        _window.Activate();
    }

    private void OnWindowClosing(MainWindow window, MainViewModel main, CancelEventArgs args)
    {
        var settings = _settings!;
        var bounds = window.RestoreBounds;
        if (!bounds.IsEmpty)
        {
            settings.WindowWidth = bounds.Width;
            settings.WindowHeight = bounds.Height;
        }
        settings.LastPage = main.SelectedItem.Id;
        _save!();
        if (_exiting) return;

        if (NeedsBackground)
        {
            args.Cancel = true;
            UpdateTray();
            window.Hide();
        }
        else
        {
            _exiting = true;
            Dispatcher.BeginInvoke(() => Shutdown());
        }
    }

    private void ExitApp()
    {
        if (_exiting) return;
        _exiting = true;
        _window?.Close();
        Shutdown();
    }

    private static void OnUnhandled(ILogService log, DispatcherUnhandledExceptionEventArgs args)
    {
        log.Error("Unhandled UI error.", args.Exception);
        MessageBox.Show(Loc.T("common.error"), "LankciTweaks", MessageBoxButton.OK, MessageBoxImage.Warning);
        args.Handled = true;
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _effects?.Dispose(); // puts the taskbar back
        _hotkeys?.Dispose();
        _tray?.Dispose();
        _watcher?.Dispose();
        _show?.Dispose();
        _instance?.Dispose();
        base.OnExit(e);
    }

    private sealed class EffectsHost(Action update) : Taskbar.ITaskbarEffectsHost
    {
        public void Update() => update();
    }
}
