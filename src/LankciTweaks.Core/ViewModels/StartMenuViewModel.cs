using LankciTweaks.Core;
using LankciTweaks.Models;
using LankciTweaks.Services;
using static LankciTweaks.Localization.Loc;

namespace LankciTweaks.ViewModels;

public interface IStartMenuHost
{
    void ShowMenu();
    /// <returns>False if the shortcut could not be registered.</returns>
    bool ApplyKeys();
}

public sealed record Choice(string Value, string Label)
{
    public override string ToString() => Label;
}

/// <summary>The Start Menu settings page. These are application settings, not Windows changes.</summary>
public sealed class StartMenuViewModel : ObservableObject
{
    private readonly AppSettings _settings;
    private readonly Action _save;
    private readonly IStartMenuHost _host;
    private readonly IDialogService _dialogs;
    private readonly NotificationCenter _notifications;

    public StartMenuViewModel(AppSettings settings, Action save, IStartMenuHost host,
        IDialogService dialogs, NotificationCenter notifications)
    {
        (_settings, _save, _host, _dialogs, _notifications) = (settings, save, host, dialogs, notifications);
        OpenCommand = new RelayCommand(_ => host.ShowMenu());
        DefaultsCommand = new RelayCommand(_ =>
        {
            // Copy into the existing object: the menu and pin list keep a reference to it.
            var d = new StartMenuSettings();
            (Menu.Width, Menu.Height, Menu.CornerRadius, Menu.Opacity) = (d.Width, d.Height, d.CornerRadius, d.Opacity);
            (Menu.AnimationMs, Menu.IconSize, Menu.MaxPinned) = (d.AnimationMs, d.IconSize, d.MaxPinned);
            (Menu.Theme, Menu.Background) = (d.Theme, d.Background);
            (Menu.HotkeyEnabled, Menu.Modifiers, Menu.Key, Menu.UseWindowsKey) = (false, d.Modifiers, d.Key, false);
            _save();
            _host.ApplyKeys();
            OnPropertyChanged("");
        });
    }

    private StartMenuSettings Menu => _settings.StartMenu;

    public IReadOnlyList<Choice> Themes { get; } =
        [new("system", T("sm.system")), new("dark", T("mode.Dark")), new("light", T("mode.Light"))];
    public IReadOnlyList<string> Keys { get; } =
        ["Space", "Z", "X", "C", "Q", "S", "A", "W", "F1", "F2", "F8", "F12"];

    public double Width { get => Menu.Width; set { Menu.Width = value; Saved(); } }
    public double Height { get => Menu.Height; set { Menu.Height = value; Saved(); } }
    public double CornerRadius { get => Menu.CornerRadius; set { Menu.CornerRadius = value; Saved(); } }
    public double Opacity { get => Menu.Opacity; set { Menu.Opacity = value; Saved(); } }
    public int AnimationMs { get => Menu.AnimationMs; set { Menu.AnimationMs = value; Saved(); } }
    public int IconSize { get => Menu.IconSize; set { Menu.IconSize = value; Saved(); } }
    public int MaxPinned { get => Menu.MaxPinned; set { Menu.MaxPinned = value; Saved(); } }
    public string Theme { get => Menu.Theme; set { Menu.Theme = value; Saved(); } }
    public string Background
    {
        get => Menu.Background;
        set { if (value.Length == 0 || HexColor.IsValid(value)) { Menu.Background = value; Saved(); } }
    }

    public bool HotkeyEnabled { get => Menu.HotkeyEnabled; set { Menu.HotkeyEnabled = value; Keyed(); } }
    public bool Alt { get => Has(1); set => SetModifier(1, value); }
    public bool Ctrl { get => Has(2); set => SetModifier(2, value); }
    public bool Shift { get => Has(4); set => SetModifier(4, value); }
    public string Key { get => Menu.Key; set { Menu.Key = value; Keyed(); } }

    public bool UseWindowsKey
    {
        get => Menu.UseWindowsKey;
        set
        {
            if (value && !_dialogs.Confirm(T("nav.startmenu"), T("sm.winConfirm"), T("common.ok")))
            {
                OnPropertyChanged();
                return;
            }
            Menu.UseWindowsKey = value;
            Keyed();
        }
    }

    public RelayCommand OpenCommand { get; }
    public RelayCommand DefaultsCommand { get; }

    private bool Has(int bit) => (Menu.Modifiers & bit) != 0;

    private void SetModifier(int bit, bool on)
    {
        var next = on ? Menu.Modifiers | bit : Menu.Modifiers & ~bit;
        if (next != 0) Menu.Modifiers = next; // a shortcut needs at least one modifier
        Keyed();
    }

    private void Keyed()
    {
        Saved();
        if (!_host.ApplyKeys()) _notifications.Show(T("sm.hotkeyBusy"), false);
    }

    private void Saved()
    {
        Menu.Sanitize();
        _save();
        OnPropertyChanged("");
    }
}
