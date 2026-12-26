using LankciTweaks.Core;
using LankciTweaks.Models;
using LankciTweaks.Services;
using LankciTweaks.StartMenu;
using static LankciTweaks.Localization.Loc;

namespace LankciTweaks.ViewModels;

public sealed class AppItem(AppEntry entry, IAppCatalog catalog, bool pinned)
{
    private object? _icon;
    public string Id => entry.Id;
    public string Name => entry.Name;
    public object? Icon => _icon ??= catalog.GetIcon(entry.Id);
    public string PinText => T(pinned ? "menu.unpin" : "menu.pin");
    public override string ToString() => Name;
}

/// <summary>The content of the Start menu window.</summary>
public sealed class MenuViewModel : ObservableObject
{
    private readonly IAppCatalog _catalog;
    private readonly AppSettings _settings;
    private readonly PinService _pins;
    private IReadOnlyList<AppEntry> _apps = [];
    private string _query = "";
    private bool _showAll;
    private bool _loading;
    private string _message = "";

    public MenuViewModel(IAppCatalog catalog, AppSettings settings, Action save,
        IPowerActions power, IDialogService dialogs)
    {
        _catalog = catalog;
        _settings = settings;
        _pins = new PinService(settings.StartMenu, save);
        LaunchCommand = new RelayCommand(p =>
        {
            // Only ids Windows itself reported are ever launched.
            if (p is not AppItem item || _apps.All(a => a.Id != item.Id)) return;
            if (!catalog.Launch(item.Id)) { Message = T("menu.launchFailed"); return; }
            _pins.Launched(item.Id);
            CloseRequested?.Invoke(this, EventArgs.Empty);
        });
        PinCommand = new RelayCommand(p =>
        {
            if (p is not AppItem item) return;
            Message = _pins.Toggle(item.Id) ? "" : T("menu.pinFull");
            Notify();
        });
        ToggleAllCommand = new RelayCommand(_ => { ShowAll = !ShowAll; });
        PowerCommand = new RelayCommand(p =>
        {
            if (p is not PowerAction action) return;
            CloseRequested?.Invoke(this, EventArgs.Empty);
            if (action is PowerAction.SignOut or PowerAction.Restart or PowerAction.ShutDown &&
                !dialogs.Confirm(T("menu.power"), T("menu.powerConfirm", T("menu." + action)), T("menu." + action)))
                return;
            power.Run(action);
        });
    }

    public event EventHandler? CloseRequested;

    /// <summary>Settings are replaced when the user restores menu defaults.</summary>
    public PinService Pins => _pins;

    public string Query
    {
        get => _query;
        set { if (SetProperty(ref _query, value)) Notify(); }
    }

    public bool ShowAll
    {
        get => _showAll;
        set { if (SetProperty(ref _showAll, value)) Notify(); }
    }

    public string Message { get => _message; private set => SetProperty(ref _message, value); }
    public string UserName => Environment.UserName;
    public string UserInitial => UserName.Length > 0 ? UserName[..1].ToUpperInvariant() : "?";
    public bool IsGrid => Query.Trim().Length == 0 && !ShowAll;
    public bool IsList => !IsGrid;
    public bool HasRecent => IsGrid && Recent.Count > 0;

    public string Heading =>
        _loading && _apps.Count == 0 ? T("menu.loading")
        : Query.Trim().Length > 0 ? T("menu.results")
        : ShowAll ? T("menu.all") : T("menu.pinned");
    public string ToggleText => ShowAll ? T("menu.pinned") : T("menu.all");
    public string Hint => IsGrid && Items.Count == 0 && !_loading ? T("menu.hint") : "";

    public IReadOnlyList<AppItem> Items { get; private set; } = [];
    public IReadOnlyList<AppItem> Recent { get; private set; } = [];

    public async Task LoadAsync()
    {
        _loading = true;
        Notify();
        var found = AppList.Normalize(await _catalog.DiscoverAsync());
        _loading = false;
        if (found.Count > 0) _apps = found;
        Notify();
    }

    public void Reset()
    {
        _query = "";
        _showAll = false;
        Message = "";
        Notify();
    }

    private void Notify()
    {
        AppItem Item(AppEntry e) => new(e, _catalog, _settings.StartMenu.Pinned.Contains(e.Id));
        var source = Query.Trim().Length > 0 ? AppList.Search(_apps, Query) : ShowAll ? _apps : _pins.Pinned(_apps);
        Items = source.Select(Item).ToList();
        Recent = _pins.Recent(_apps).Take(4).Select(Item).ToList();
        OnPropertyChanged("");
    }

    public RelayCommand LaunchCommand { get; }
    public RelayCommand PinCommand { get; }
    public RelayCommand ToggleAllCommand { get; }
    public RelayCommand PowerCommand { get; }
}
