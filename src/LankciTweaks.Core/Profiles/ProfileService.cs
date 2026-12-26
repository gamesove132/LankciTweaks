using System.Text.Json;
using LankciTweaks.Backup;
using LankciTweaks.Compatibility;
using LankciTweaks.Models;
using LankciTweaks.Services;

namespace LankciTweaks.Profiles;

public sealed class Profile
{
    public string Name { get; set; } = "";
    public Dictionary<string, int> Settings { get; set; } = [];
    public TaskbarEffectSettings Effects { get; set; } = new();
}

public sealed record ProfileResult(int Applied, int Skipped, int Failed);

public sealed class ProfileService(string path, SettingChangeService changes, ILogService log)
{
    public const string Custom = "Custom";
    private const int MaxBytes = 64 * 1024;
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

    public static IReadOnlyList<string> BuiltInNames { get; } = ["Windows11", "Classic", "Minimal"];

    private static Profile Make(string name, TaskbarEffectSettings effects, params (string Id, int Value)[] values) =>
        new() { Name = name, Effects = effects, Settings = values.ToDictionary(v => v.Id, v => v.Value) };

    public static Profile BuiltIn(string name) => name switch
    {
        "Windows11" => Make(name, new() { Center = true, OwnButton = true, Style = TaskbarStyle.Blurred },
            (SettingCatalog.TaskbarAlignment, 1), (SettingCatalog.SearchBox, 1), (SettingCatalog.Combine, 0),
            (SettingCatalog.Transparency, 1)),
        "Classic" => Make(name, new(),
            (SettingCatalog.TaskbarAlignment, 0), (SettingCatalog.SearchBox, 2), (SettingCatalog.SmallIcons, 0),
            (SettingCatalog.TaskView, 1)),
        "Minimal" => Make(name, new() { Center = true, Style = TaskbarStyle.Transparent },
            (SettingCatalog.SearchBox, 0), (SettingCatalog.TaskView, 0), (SettingCatalog.SmallIcons, 1)),
        _ => Make(Custom, new())
    };

    /// <summary>Built-ins, then Custom, then the user's own profiles.</summary>
    public IReadOnlyList<Profile> All()
    {
        var user = LoadUser();
        var custom = user.FirstOrDefault(p => p.Name == Custom) ?? BuiltIn(Custom);
        return [.. BuiltInNames.Select(BuiltIn), custom, .. user.Where(p => p.Name != Custom)];
    }

    public void SaveUser(Profile profile)
    {
        if (BuiltInNames.Contains(profile.Name)) throw new InvalidDataException("Built-in profiles cannot be replaced.");
        var list = LoadUser().Where(p => p.Name != profile.Name).Append(Validate(profile)).ToList();
        Write(path, list);
    }

    /// <summary>Removes a user profile; for Custom this restores its empty default.</summary>
    public void Delete(string name) => Write(path, LoadUser().Where(p => p.Name != name).ToList());

    public Profile Capture(string name, TaskbarEffectSettings effects) => new()
    {
        Name = name,
        Effects = effects.Copy(),
        Settings = SettingCatalog.All
            .Select(changes.GetState)
            .Where(s => s.Compatibility.CanApply && s.Current is { } v && s.Definition.Values.Contains(v))
            .ToDictionary(s => s.Definition.Id, s => s.Current!.Value)
    };

    public void Export(Profile profile, string file) => Write(file, profile);

    public Profile Import(string file)
    {
        if (new FileInfo(file).Length > MaxBytes) throw new InvalidDataException("Profile file is too large.");
        var profile = Validate(JsonSerializer.Deserialize<Profile>(File.ReadAllText(file), Options)
                               ?? throw new InvalidDataException("Empty profile."));
        if (BuiltInNames.Contains(profile.Name)) profile.Name += " (import)";
        SaveUser(profile);
        return profile;
    }

    /// <summary>Applies compatible settings through the backup service. Effects are handled by the caller.</summary>
    public ProfileResult Apply(Profile profile)
    {
        int applied = 0, skipped = 0, failed = 0;
        foreach (var (id, value) in profile.Settings)
        {
            var setting = SettingCatalog.Find(id);
            if (setting is null || !CompatibilityService.Evaluate(setting, changes.Windows).CanApply) skipped++;
            else if (changes.Apply(id, value).Success) applied++;
            else failed++;
        }
        return new(applied, skipped, failed);
    }

    private static Profile Validate(Profile profile)
    {
        profile.Name = (profile.Name ?? "").Trim();
        if (profile.Name.Length is 0 or > 40) throw new InvalidDataException("Invalid profile name.");
        profile.Settings ??= [];
        if (profile.Settings.Any(s => SettingCatalog.Find(s.Key)?.Values.Contains(s.Value) != true))
            throw new InvalidDataException("Unknown setting or value.");
        (profile.Effects ??= new()).Sanitize();
        profile.Effects.ApplyOnStartup = false; // an imported file must not enable anything at startup
        return profile;
    }

    private List<Profile> LoadUser()
    {
        try
        {
            if (!File.Exists(path)) return [];
            return (JsonSerializer.Deserialize<List<Profile>>(File.ReadAllText(path), Options) ?? [])
                .Where(p => p is not null).Select(Validate).ToList();
        }
        catch (Exception e) when (e is JsonException or IOException or InvalidDataException or UnauthorizedAccessException)
        {
            log.Error("Profiles could not be read.", e);
            try { File.Copy(path, path + ".bad", overwrite: true); }
            catch (Exception copy) when (copy is IOException or UnauthorizedAccessException) { log.Error("Copy failed.", copy); }
            return [];
        }
    }

    private static void Write<T>(string file, T value)
    {
        var folder = Path.GetDirectoryName(Path.GetFullPath(file))!;
        Directory.CreateDirectory(folder);
        File.WriteAllText(file + ".tmp", JsonSerializer.Serialize(value, Options));
        File.Move(file + ".tmp", file, overwrite: true);
    }
}
