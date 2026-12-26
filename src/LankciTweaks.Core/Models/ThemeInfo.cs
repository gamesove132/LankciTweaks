namespace LankciTweaks.Models;

public enum ColorMode { Unknown, Light, Dark }

public sealed record ThemeInfo(ColorMode AppMode, ColorMode SystemMode, bool? TransparencyEnabled);
