using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Threading;
using LankciTweaks.Backup;
using LankciTweaks.Core;
using LankciTweaks.Services;
using LankciTweaks.ViewModels;
using LankciTweaks.Views;
using LankciTweaks.WindowsIntegration;

namespace LankciTweaks;

public partial class App : Application
{
    private Mutex? _instance;
    private SystemThemeWatcher? _watcher;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _instance = new Mutex(true, @"Local\Lankci.LankciTweaks", out var isFirst);
        if (!isFirst)
        {
            MessageBox.Show("LankciTweaks is already running.", "LankciTweaks");
            Shutdown();
            return;
        }

        var data = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Lankci", "LankciTweaks");

        // Composition root: plain constructor injection, no container needed at this size.
        var log = new FileLogger(Path.Combine(data, "logs", "app.log"));
        var store = new JsonSettingsStore(Path.Combine(data, "settings.json"), log);
        var registry = new RegistryReader();
        var versions = new WindowsVersionService(registry, new SystemEnvironment());
        var themes = new ThemeDetectionService(registry);
        var launcher = new SettingsLauncher(log);
        var userRegistry = new UserRegistry();
        var changes = new SettingChangeService(userRegistry,
            new JsonBackupStore(Path.Combine(data, "backups.json"), log), versions, new SystemNotifier(), log);
        var notifications = new NotificationCenter();
        var dialogs = new DialogService();
        var accent = new AccentColorProvider();
        DispatcherUnhandledException += (_, args) => OnUnhandled(log, args);

        var settings = store.Load();
        var version = Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) ?? "unknown";

        MainViewModel? main = null;
        ObservableObject CreatePage(string id) => id switch
        {
            "dashboard" => new DashboardViewModel(
                versions, themes, launcher, changes, version, target => main!.Navigate(target)),
            "taskbar" => new SettingsPageViewModel("taskbar", "Taskbar",
                "Settings Windows itself provides, written per user with a backup. Custom colors, " +
                "transparency levels and rounded corners are unsupported: there is no supported public API.",
                "ms-settings:taskbar", changes, dialogs, notifications, launcher),
            "appearance" => new SettingsPageViewModel("appearance", "Appearance",
                "Theme mode and colorization color follow Windows. To pick a different accent color or " +
                "switch light and dark mode, use Windows Settings.",
                "ms-settings:personalization-colors", changes, dialogs, notifications, launcher,
                () =>
                {
                    var theme = themes.Detect();
                    return
                    [
                        $"App mode: {theme.AppMode}",
                        $"Windows mode: {theme.SystemMode}",
                        $"Colorization color reported by Windows: {accent.GetColorizationColor() ?? "unknown"}"
                    ];
                },
                accent.GetColorizationColor),
            "backup" => new BackupViewModel(changes, dialogs, notifications),
            _ => new ModulePageViewModel(ModuleCatalog.All.First(m => m.Id == id), launcher)
        };

        main = new MainViewModel(CreatePage, settings.LastPage);

        // Event-driven theme refresh; no polling.
        _watcher = new SystemThemeWatcher(() => Dispatcher.BeginInvoke(() => main.RefreshPages()));

        var window = new MainWindow
        {
            DataContext = main,
            Width = Math.Min(settings.WindowWidth, SystemParameters.WorkArea.Width),
            Height = Math.Min(settings.WindowHeight, SystemParameters.WorkArea.Height)
        };
        window.Notifications.DataContext = notifications;
        window.Closing += (_, _) =>
        {
            var bounds = window.RestoreBounds;
            if (!bounds.IsEmpty)
            {
                settings.WindowWidth = bounds.Width;
                settings.WindowHeight = bounds.Height;
            }
            settings.LastPage = main.SelectedItem.Id;
            store.Save(settings);
        };
        // Values changed in Windows Settings are picked up when the user comes back.
        window.Activated += (_, _) => main.RefreshPages();
        window.Show();
        log.Info($"Started version {version} on build {Environment.OSVersion.Version.Build}.");
    }

    private static void OnUnhandled(ILogService log, DispatcherUnhandledExceptionEventArgs args)
    {
        log.Error("Unhandled UI error.", args.Exception);
        MessageBox.Show("Something went wrong. Details were written to the local log.", "LankciTweaks",
            MessageBoxButton.OK, MessageBoxImage.Warning);
        args.Handled = true;
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _watcher?.Dispose();
        _instance?.Dispose();
        base.OnExit(e);
    }
}
