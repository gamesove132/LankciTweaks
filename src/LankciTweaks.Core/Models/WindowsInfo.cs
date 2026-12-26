namespace LankciTweaks.Models;

public enum WindowsFamily { Unknown, Windows10, Windows11 }

public enum SupportLevel
{
    /// <summary>A build this release knows about.</summary>
    Supported,
    /// <summary>Newer or unrecognised build: the app runs, but must not modify the system.</summary>
    Untested,
    Unsupported
}

public sealed record WindowsInfo(
    WindowsFamily Family,
    int Build,
    int Revision,
    string DisplayVersion,
    string Edition,
    string Architecture,
    SupportLevel Support)
{
    public string ProductName => Family switch
    {
        WindowsFamily.Windows10 => "Windows 10",
        WindowsFamily.Windows11 => "Windows 11",
        _ => "Unknown Windows"
    };

    public string BuildText => Revision > 0 ? $"{Build}.{Revision}" : $"{Build}";

    /// <summary>Future modules must check this before writing anything.</summary>
    public bool ModificationsAllowed => Support == SupportLevel.Supported;
}
