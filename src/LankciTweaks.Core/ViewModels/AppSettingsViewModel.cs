using LankciTweaks.Core;
using LankciTweaks.Localization;
using LankciTweaks.Models;
using static LankciTweaks.Localization.Loc;

namespace LankciTweaks.ViewModels;

/// <summary>The Settings page: language and background behaviour.</summary>
public sealed class AppSettingsViewModel : ObservableObject
{
    private Choice _selected;

    public AppSettingsViewModel(AppSettings settings, Action save, Loc loc, Action exit)
    {
        Languages = [new(Auto, T("app.auto")), .. Loc.Languages.Select(l => new Choice(l.Code, l.NativeName))];
        _selected = Languages.FirstOrDefault(c => c.Value == settings.Language) ?? Languages[0];

        void Use(string code)
        {
            settings.PreviousLanguage = settings.Language;
            settings.Language = code;
            save();
            loc.SetLanguage(code); // the shell rebuilds the pages in response
        }

        ApplyCommand = new RelayCommand(_ => Use(Selected.Value));
        PreviousCommand = new RelayCommand(_ => Use(settings.PreviousLanguage!), _ => settings.PreviousLanguage is not null);
        ExitCommand = new RelayCommand(_ => exit());
        _settings = settings;
        _save = save;
    }

    private readonly AppSettings _settings;
    private readonly Action _save;

    public IReadOnlyList<Choice> Languages { get; }
    public Choice Selected { get => _selected; set => SetProperty(ref _selected, value); }
    public bool KeepInTray
    {
        get => _settings.KeepInTray;
        set { _settings.KeepInTray = value; _save(); OnPropertyChanged(); }
    }
    public RelayCommand ApplyCommand { get; }
    public RelayCommand PreviousCommand { get; }
    public RelayCommand ExitCommand { get; }
}
