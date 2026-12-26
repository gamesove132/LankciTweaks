using LankciTweaks.Compatibility;
using LankciTweaks.Core;
using LankciTweaks.Models;
using LankciTweaks.Profiles;
using LankciTweaks.Services;
using LankciTweaks.Taskbar;
using static LankciTweaks.Localization.Loc;

namespace LankciTweaks.ViewModels;

public sealed record ProfileRow(Profile Profile, string Title, string Details, bool IsUser, string DeleteText);

public sealed class ThemesViewModel : ObservableObject
{
    private readonly ProfileService _profiles;
    private string _newName = "";

    public ThemesViewModel(ProfileService profiles, AppSettings settings, Action save, CompatibilityResult effects,
        ITaskbarEffectsHost host, IDialogService dialogs, IFileDialogs files, NotificationCenter notifications)
    {
        _profiles = profiles;

        // File problems become a notification instead of a crash.
        void Try(Action action)
        {
            try { action(); Refresh(); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException
                                        or InvalidDataException or System.Text.Json.JsonException)
            {
                notifications.Show(T("prof.bad"), false);
            }
        }

        ApplyCommand = new AsyncRelayCommand(async p =>
        {
            var row = (ProfileRow)p!;
            if (!dialogs.Confirm(T("nav.themes"), T("prof.confirm", row.Title, row.Details), T("common.ok"))) return;
            var result = await Task.Run(() => profiles.Apply(row.Profile));
            if (effects.CanApply)
            {
                var startup = settings.Effects.ApplyOnStartup;
                settings.Effects = row.Profile.Effects.Copy();
                settings.Effects.ApplyOnStartup = startup;
                save();
                host.Update();
            }
            notifications.Show(T("prof.applied", result.Applied, result.Skipped, result.Failed), result.Failed == 0);
        });
        SaveCommand = new RelayCommand(_ => Try(() =>
        {
            var name = NewName.Trim().Length == 0 ? ProfileService.Custom : NewName.Trim();
            profiles.SaveUser(profiles.Capture(name, settings.Effects));
            NewName = "";
            notifications.Show(T("prof.done"), true);
        }));
        DeleteCommand = new RelayCommand(p =>
        {
            var row = (ProfileRow)p!;
            if (dialogs.Confirm(row.DeleteText, row.Title, row.DeleteText)) Try(() => profiles.Delete(row.Profile.Name));
        });
        ExportCommand = new RelayCommand(p =>
        {
            var row = (ProfileRow)p!;
            if (files.PickSave(row.Profile.Name + ".json") is { } file)
                Try(() => { profiles.Export(row.Profile, file); notifications.Show(T("prof.done"), true); });
        });
        ImportCommand = new RelayCommand(_ =>
        {
            if (files.PickOpen() is { } file)
                Try(() => { profiles.Import(file); notifications.Show(T("prof.done"), true); });
        });
    }

    public string NewName { get => _newName; set => SetProperty(ref _newName, value); }

    public IReadOnlyList<ProfileRow> Rows => _profiles.All().Select(p =>
    {
        var builtIn = ProfileService.BuiltInNames.Contains(p.Name);
        var custom = p.Name == ProfileService.Custom;
        var details = p.Settings.Select(s => SettingCatalog.Find(s.Key) is { } d ? $"{d.Title}: {d.Label(s.Value)}" : s.Key)
            .ToList();
        if (p.Effects.Center) details.Add(T("fx.center"));
        if (p.Effects.OwnButton) details.Add(T("fx.button"));
        if (p.Effects.Style != TaskbarStyle.Standard)
            details.Add($"{T("fx.style")}: {T($"fx.style.{(int)p.Effects.Style}")}");
        return new ProfileRow(p, builtIn || custom ? T("prof." + p.Name) : p.Name,
            string.Join("\n", details), !builtIn, T(custom ? "prof.reset" : "prof.delete"));
    }).ToList();

    public AsyncRelayCommand ApplyCommand { get; }
    public RelayCommand SaveCommand { get; }
    public RelayCommand DeleteCommand { get; }
    public RelayCommand ExportCommand { get; }
    public RelayCommand ImportCommand { get; }

    private void Refresh() => OnPropertyChanged(nameof(Rows));
}
