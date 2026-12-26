using LankciTweaks.Models;

namespace LankciTweaks.StartMenu;

/// <param name="Id">The id Windows reports in the Applications folder.</param>
public sealed record AppEntry(string Id, string Name);

public interface IAppCatalog
{
    Task<IReadOnlyList<AppEntry>> DiscoverAsync();
    /// <summary>A platform image object, or null.</summary>
    object? GetIcon(string id);
    bool Launch(string id);
}

public enum PowerAction { Lock, Sleep, SignOut, Restart, ShutDown }

public interface IPowerActions { void Run(PowerAction action); }

public static class AppList
{
    /// <summary>Drops blank and duplicate entries and sorts by name.</summary>
    public static IReadOnlyList<AppEntry> Normalize(IEnumerable<AppEntry> apps) => apps
        .Where(a => !string.IsNullOrWhiteSpace(a.Id) && !string.IsNullOrWhiteSpace(a.Name))
        .DistinctBy(a => a.Id, StringComparer.OrdinalIgnoreCase)
        .OrderBy(a => a.Name, StringComparer.CurrentCultureIgnoreCase)
        .ToList();

    /// <summary>Name prefix first, then word prefix, then anywhere.</summary>
    public static IReadOnlyList<AppEntry> Search(IEnumerable<AppEntry> apps, string query)
    {
        query = query.Trim();
        if (query.Length == 0) return apps.ToList();
        const StringComparison c = StringComparison.CurrentCultureIgnoreCase;
        int Rank(string name) =>
            name.StartsWith(query, c) ? 0
            : name.Split(' ', '-', '.').Any(w => w.StartsWith(query, c)) ? 1
            : name.Contains(query, c) ? 2 : 3;
        return apps.Select(a => (a, r: Rank(a.Name))).Where(x => x.r < 3).OrderBy(x => x.r).Select(x => x.a).ToList();
    }
}

/// <summary>Pinned and recently launched apps, stored in the application settings.</summary>
public sealed class PinService(StartMenuSettings settings, Action save)
{
    public bool IsPinned(string id) => settings.Pinned.Contains(id);

    /// <returns>False if the pinned limit prevents pinning.</returns>
    public bool Toggle(string id)
    {
        if (!settings.Pinned.Remove(id))
        {
            if (settings.Pinned.Count >= settings.MaxPinned) return false;
            settings.Pinned.Add(id);
        }
        save();
        return true;
    }

    public void Launched(string id)
    {
        settings.Recent.Remove(id);
        settings.Recent.Insert(0, id);
        if (settings.Recent.Count > 6) settings.Recent.RemoveRange(6, settings.Recent.Count - 6);
        save();
    }

    public IReadOnlyList<AppEntry> Pinned(IReadOnlyList<AppEntry> apps) => Pick(settings.Pinned, apps);
    public IReadOnlyList<AppEntry> Recent(IReadOnlyList<AppEntry> apps) => Pick(settings.Recent, apps);

    private static List<AppEntry> Pick(IEnumerable<string> ids, IReadOnlyList<AppEntry> apps) =>
        ids.Select(id => apps.FirstOrDefault(a => a.Id == id)).OfType<AppEntry>().ToList();
}
