using LankciTweaks.Core;
using LankciTweaks.Services;

namespace LankciTweaks.ViewModels;

public sealed record NavItem(string Id, string Title, string IconKey);

public sealed class MainViewModel : ObservableObject
{
    private readonly Func<string, ObservableObject> _createPage;
    private readonly Dictionary<string, ObservableObject> _pages = [];
    private NavItem _selected;
    private ObservableObject _currentPage;

    /// <param name="createPage">Called once per page, the first time it is opened.</param>
    public MainViewModel(Func<string, ObservableObject> createPage, string startPage)
    {
        _createPage = createPage;
        Items = [new NavItem("dashboard", "Dashboard", "Icon.Dashboard"),
                 .. ModuleCatalog.All.Select(m => new NavItem(m.Id, m.Title, m.IconKey))];
        _selected = Items.FirstOrDefault(i => i.Id == startPage) ?? Items[0];
        _currentPage = GetPage(_selected.Id);
    }

    public IReadOnlyList<NavItem> Items { get; }

    public NavItem SelectedItem
    {
        get => _selected;
        set
        {
            if (value is null || !SetProperty(ref _selected, value)) return;
            CurrentPage = GetPage(value.Id);
            (CurrentPage as IRefreshable)?.Refresh();
        }
    }

    public ObservableObject CurrentPage
    {
        get => _currentPage;
        private set => SetProperty(ref _currentPage, value);
    }

    public void Navigate(string id)
    {
        if (Items.FirstOrDefault(i => i.Id == id) is { } item) SelectedItem = item;
    }

    /// <summary>Re-reads system state on every page opened so far.</summary>
    public void RefreshPages()
    {
        foreach (var page in _pages.Values.OfType<IRefreshable>().ToList()) page.Refresh();
    }

    private ObservableObject GetPage(string id)
    {
        if (!_pages.TryGetValue(id, out var page)) _pages[id] = page = _createPage(id);
        return page;
    }
}
