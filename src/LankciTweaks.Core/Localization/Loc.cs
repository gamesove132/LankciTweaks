using System.Globalization;
using System.Text.Json;
using LankciTweaks.Core;

namespace LankciTweaks.Localization;

/// <summary>Translations from embedded JSON files. English is the fallback for any missing text.</summary>
public sealed class Loc : ObservableObject
{
    public const string Auto = "auto";

    public static IReadOnlyList<(string Code, string NativeName)> Languages { get; } =
    [
        ("uk", "Українська"), ("en", "English"), ("ru", "Русский"), ("pl", "Polski"),
        ("de", "Deutsch"), ("fr", "Français"), ("it", "Italiano"), ("es", "Español")
    ];

    public static Loc Instance { get; } = new();

    private readonly IReadOnlyDictionary<string, string> _english = Read("en");
    private IReadOnlyDictionary<string, string> _current;

    public Loc() => _current = _english;

    public string Code { get; private set; } = "en";
    public event EventHandler? Changed;

    public string this[string key] =>
        _current.TryGetValue(key, out var text) && text.Length > 0 ? text
        : _english.GetValueOrDefault(key, key);

    public static string T(string key, params object?[] args) =>
        args.Length == 0 ? Instance[key] : string.Format(CultureInfo.CurrentCulture, Instance[key], args);

    public static string Resolve(string choice, CultureInfo windows)
    {
        var code = choice == Auto ? windows.TwoLetterISOLanguageName : choice;
        return Languages.Any(l => l.Code == code) ? code : "en";
    }

    public void SetLanguage(string choice, CultureInfo? windows = null)
    {
        Code = Resolve(choice, windows ?? CultureInfo.CurrentUICulture);
        _current = Code == "en" ? _english : Read(Code);
        OnPropertyChanged("Item[]");
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public static IReadOnlyDictionary<string, string> Read(string code)
    {
        using var stream = typeof(Loc).Assembly.GetManifestResourceStream($"Lang.{code}.json");
        return stream is null
            ? new Dictionary<string, string>()
            : JsonSerializer.Deserialize<Dictionary<string, string>>(stream)!;
    }
}
