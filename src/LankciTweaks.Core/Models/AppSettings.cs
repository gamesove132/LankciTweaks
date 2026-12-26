namespace LankciTweaks.Models;

public sealed class AppSettings
{
    public const int CurrentSchema = 1;

    public int SchemaVersion { get; set; } = CurrentSchema;
    public double WindowWidth { get; set; } = 1040;
    public double WindowHeight { get; set; } = 680;
    public string LastPage { get; set; } = "dashboard";
    public string Language { get; set; } = "auto";
    public string? PreviousLanguage { get; set; }
    public bool KeepInTray { get; set; } = true;
    public StartMenuSettings StartMenu { get; set; } = new();
    public TaskbarEffectSettings Effects { get; set; } = new();

    /// <summary>Replaces out-of-range or missing values with safe ones.</summary>
    public AppSettings Sanitize()
    {
        SchemaVersion = CurrentSchema;
        WindowWidth = double.IsFinite(WindowWidth) ? Math.Clamp(WindowWidth, 640, 7680) : 1040;
        WindowHeight = double.IsFinite(WindowHeight) ? Math.Clamp(WindowHeight, 480, 4320) : 680;
        LastPage = string.IsNullOrWhiteSpace(LastPage) ? "dashboard" : LastPage;
        Language = string.IsNullOrWhiteSpace(Language) ? "auto" : Language;
        (StartMenu ??= new()).Sanitize();
        (Effects ??= new()).Sanitize();
        return this;
    }
}

public sealed class StartMenuSettings
{
    public double Width { get; set; } = 640;
    public double Height { get; set; } = 700;
    public double CornerRadius { get; set; } = 12;
    public double Opacity { get; set; } = 0.97;
    public int AnimationMs { get; set; } = 160;
    public int IconSize { get; set; } = 32;
    public int MaxPinned { get; set; } = 18;
    /// <summary>"system", "dark" or "light".</summary>
    public string Theme { get; set; } = "system";
    public string Background { get; set; } = "";
    public bool HotkeyEnabled { get; set; }
    /// <summary>RegisterHotKey modifiers: Alt 1, Ctrl 2, Shift 4.</summary>
    public int Modifiers { get; set; } = 1 | 4;
    public string Key { get; set; } = "Space";
    public bool UseWindowsKey { get; set; }
    public List<string> Pinned { get; set; } = [];
    public List<string> Recent { get; set; } = [];

    public void Sanitize()
    {
        Width = Clamp(Width, 420, 1100, 640);
        Height = Clamp(Height, 420, 1000, 700);
        CornerRadius = Clamp(CornerRadius, 0, 32, 12);
        Opacity = Clamp(Opacity, 0.5, 1, 0.97);
        AnimationMs = Math.Clamp(AnimationMs, 0, 600);
        IconSize = Math.Clamp(IconSize, 20, 48);
        MaxPinned = Math.Clamp(MaxPinned, 4, 48);
        Theme = Theme is "dark" or "light" ? Theme : "system";
        Background = HexColor.IsValid(Background) ? Background : "";
        Modifiers &= 7;
        if (Modifiers == 0) Modifiers = 1 | 4;
        Key = string.IsNullOrWhiteSpace(Key) ? "Space" : Key;
        Pinned = (Pinned ?? []).Where(p => !string.IsNullOrWhiteSpace(p)).Distinct().ToList();
        Recent = (Recent ?? []).Where(p => !string.IsNullOrWhiteSpace(p)).Distinct().Take(6).ToList();
    }

    private static double Clamp(double v, double min, double max, double fallback) =>
        double.IsFinite(v) ? Math.Clamp(v, min, max) : fallback;
}

public enum TaskbarStyle { Standard, Transparent, Blurred, Colored }

public sealed class TaskbarEffectSettings
{
    public bool Center { get; set; }
    public bool OwnButton { get; set; }
    public TaskbarStyle Style { get; set; }
    public string Color { get; set; } = "";
    public double Opacity { get; set; } = 0.6;
    public bool ApplyOnStartup { get; set; }

    [System.Text.Json.Serialization.JsonIgnore]
    public bool AnyActive => Center || OwnButton || Style != TaskbarStyle.Standard;

    public void Sanitize()
    {
        if (!Enum.IsDefined(Style)) Style = TaskbarStyle.Standard;
        Color = HexColor.IsValid(Color) ? Color : "";
        Opacity = double.IsFinite(Opacity) ? Math.Clamp(Opacity, 0.05, 1) : 0.6;
    }

    public void TurnOff()
    {
        Center = OwnButton = false;
        Style = TaskbarStyle.Standard;
    }

    public TaskbarEffectSettings Copy() => (TaskbarEffectSettings)MemberwiseClone();
}

public static class HexColor
{
    public static bool IsValid(string? text) =>
        text is { Length: 7 } && text[0] == '#' && text.Skip(1).All(Uri.IsHexDigit);
}
