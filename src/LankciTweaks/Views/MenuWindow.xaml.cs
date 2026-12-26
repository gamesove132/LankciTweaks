using System.ComponentModel;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using LankciTweaks.Models;
using LankciTweaks.Services;
using LankciTweaks.StartMenu;
using LankciTweaks.ViewModels;
using LankciTweaks.WindowsIntegration;
using static LankciTweaks.Localization.Loc;

namespace LankciTweaks.Views;

public partial class MenuWindow : Window
{
    private readonly MenuViewModel _menu;
    private readonly AppSettings _settings;
    private readonly IThemeDetectionService _themes;
    private readonly ISettingsLauncher _launcher;
    private bool _closing;

    public MenuWindow(MenuViewModel menu, AppSettings settings, IThemeDetectionService themes, ISettingsLauncher launcher)
    {
        (_menu, _settings, _themes, _launcher) = (menu, settings, themes, launcher);
        InitializeComponent();
        menu.CloseRequested += OnCloseRequested;
        // The long list gets items only while shown, so icons are loaded lazily.
        menu.PropertyChanged += OnMenuChanged;
        Deactivated += (_, _) => CloseMenu();
        PreviewKeyDown += OnKey;
        PreviewTextInput += OnTyping;
        Closed += (_, _) =>
        {
            menu.CloseRequested -= OnCloseRequested;
            menu.PropertyChanged -= OnMenuChanged;
        };
    }

    public void Toggle()
    {
        if (IsVisible && !_closing) CloseMenu();
        else Open();
    }

    private async void Open()
    {
        _closing = false;
        _menu.Reset();
        Apply(_settings.StartMenu);

        var area = SystemParameters.WorkArea; // primary monitor, device-independent units
        Width = Math.Min(_settings.StartMenu.Width, area.Width - 16);
        Height = Math.Min(_settings.StartMenu.Height, area.Height - 16);
        Left = area.Left + (area.Width - Width) / 2;
        Top = area.Bottom - Height - 8;

        Show();
        Activate();
        SetForegroundWindow(new WindowInteropHelper(this).Handle);
        Search.Focus();
        Animate(true);
        await _menu.LoadAsync();
    }

    private void CloseMenu()
    {
        if (!IsVisible || _closing) return;
        _closing = true;
        Animate(false);
    }

    private void Animate(bool opening)
    {
        var ms = SystemParameters.ClientAreaAnimation ? _settings.StartMenu.AnimationMs : 0;
        if (ms == 0)
        {
            Root.BeginAnimation(OpacityProperty, null);
            Slide.BeginAnimation(TranslateTransform.YProperty, null);
            if (!opening) Hide();
            return;
        }
        var time = TimeSpan.FromMilliseconds(ms);
        var fade = new DoubleAnimation(opening ? 0 : 1, opening ? 1 : 0, time);
        if (!opening) fade.Completed += (_, _) => { if (_closing) Hide(); };
        Slide.BeginAnimation(TranslateTransform.YProperty,
            new DoubleAnimation(opening ? 24 : 0, opening ? 0 : 24, time) { EasingFunction = new CubicEase() });
        Root.BeginAnimation(OpacityProperty, fade);
    }

    private void Apply(StartMenuSettings s)
    {
        var light = s.Theme == "light" || (s.Theme == "system" && _themes.Detect().SystemMode == ColorMode.Light);
        static SolidColorBrush Solid(string hex, double opacity = 1) =>
            new((Color)ColorConverter.ConvertFromString(hex)) { Opacity = opacity };

        var background = HexColor.IsValid(s.Background) ? s.Background : light ? "#F3F3F3" : "#202020";
        Resources["Menu.Bg"] = Solid(background, s.Opacity);
        Resources["Menu.Card"] = Solid(light ? "#FFFFFF" : "#2D2D2D");
        Resources["Menu.Text"] = Solid(light ? "#151515" : "#F5F5F5");
        Resources["Menu.Muted"] = Solid(light ? "#5F5F5F" : "#B4B4B4");
        Resources["Menu.Hover"] = Solid(light ? "#DDDDDD" : "#3A3A3A");
        Resources["Menu.Accent"] = Solid(light ? "#0F7F6A" : "#4FD1B5");
        // Buttons inside the menu follow the menu theme, not the main window's.
        Resources["Brush.Text"] = Resources["Menu.Text"];
        Root.CornerRadius = new CornerRadius(s.CornerRadius);
        DataContext = new { Menu = _menu, IconSize = (double)s.IconSize };
        foreach (var button in Descendants<Button>(Root))
        {
            button.Foreground = (Brush)Resources["Menu.Text"];
            button.Background = (Brush)Resources["Menu.Card"];
        }
        UpdateLines();
    }

    private static IEnumerable<T> Descendants<T>(DependencyObject root) where T : DependencyObject
    {
        foreach (var child in LogicalTreeHelper.GetChildren(root).OfType<DependencyObject>())
        {
            if (child is T match) yield return match;
            foreach (var nested in Descendants<T>(child)) yield return nested;
        }
    }

    private void OnMenuChanged(object? sender, PropertyChangedEventArgs e) => UpdateLines();
    private void UpdateLines() => Lines.ItemsSource = _menu.IsList ? _menu.Items : null;
    private void OnCloseRequested(object? sender, EventArgs e) => CloseMenu();

    private ListBox Visible => _menu.IsGrid ? Tiles : Lines;

    private void OnKey(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            CloseMenu();
            e.Handled = true;
        }
        else if (Search.IsKeyboardFocused && e.Key == Key.Down && Visible.Items.Count > 0)
        {
            Visible.UpdateLayout();
            (Visible.ItemContainerGenerator.ContainerFromIndex(0) as ListBoxItem)?.Focus();
            e.Handled = true;
        }
        else if (e.Key == Key.Enter)
        {
            var item = Keyboard.FocusedElement is ListBoxItem focused ? focused.DataContext as AppItem
                : Search.IsKeyboardFocused ? _menu.Items.FirstOrDefault() : null;
            if (item is null) return;
            _menu.LaunchCommand.Execute(item);
            e.Handled = true;
        }
        else if (e.Key == Key.Apps && Keyboard.FocusedElement is ListBoxItem { DataContext: AppItem app } target)
        {
            ShowPinMenu(target, app);
            e.Handled = true;
        }
    }

    private void OnTyping(object sender, TextCompositionEventArgs e)
    {
        if (Search.IsKeyboardFocused || e.Text.Length == 0 || char.IsControl(e.Text[0])) return;
        Search.Focus();
        Search.Text += e.Text;
        Search.CaretIndex = Search.Text.Length;
        e.Handled = true;
    }

    private void OnItemClick(object sender, MouseButtonEventArgs e)
    {
        if (sender is ListBoxItem { DataContext: AppItem item }) _menu.LaunchCommand.Execute(item);
    }

    private void OnItemRightClick(object sender, MouseButtonEventArgs e)
    {
        if (sender is not ListBoxItem { DataContext: AppItem item } target) return;
        ShowPinMenu(target, item);
        e.Handled = true;
    }

    private void ShowPinMenu(UIElement target, AppItem item)
    {
        var pin = new MenuItem { Header = item.PinText, Foreground = Brushes.Black };
        pin.Click += (_, _) => _menu.PinCommand.Execute(item);
        new ContextMenu { PlacementTarget = target, Items = { pin }, IsOpen = true };
    }

    private void OnPower(object sender, RoutedEventArgs e)
    {
        var menu = new ContextMenu { PlacementTarget = (UIElement)sender };
        foreach (var action in Enum.GetValues<PowerAction>())
        {
            var item = new MenuItem { Header = T("menu." + action), Foreground = Brushes.Black };
            item.Click += (_, _) => _menu.PowerCommand.Execute(action);
            menu.Items.Add(item);
        }
        menu.IsOpen = true;
    }

    private void OnUser(object sender, RoutedEventArgs e)
    {
        CloseMenu();
        _launcher.Open("ms-settings:yourinfo");
    }

    [DllImport("user32.dll")] private static extern bool SetForegroundWindow(IntPtr window);
}
