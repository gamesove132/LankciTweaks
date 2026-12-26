using System.Runtime.InteropServices;

namespace LankciTweaks.WindowsIntegration;

public sealed class SystemEnvironment : ISystemEnvironment
{
    // .NET 5+ reports the real OS version here (no compatibility shimming to 6.2).
    public Version OsVersion => Environment.OSVersion.Version;

    public string Architecture => RuntimeInformation.OSArchitecture switch
    {
        System.Runtime.InteropServices.Architecture.X64 => "x64 (64-bit)",
        System.Runtime.InteropServices.Architecture.X86 => "x86 (32-bit)",
        System.Runtime.InteropServices.Architecture.Arm64 => "ARM64",
        var other => other.ToString()
    };
}
