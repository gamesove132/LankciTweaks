using LankciTweaks.Models;

namespace LankciTweaks.WindowsIntegration;

public interface IWindowsVersionService { WindowsInfo Detect(); }

public sealed class WindowsVersionService(IRegistryReader registry, ISystemEnvironment environment) : IWindowsVersionService
{
    private const string CurrentVersion = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion";

    public WindowsInfo Detect()
    {
        var version = environment.OsVersion;
        var build = version.Build;
        // The registry ProductName still says "Windows 10" on Windows 11, so family comes from the build.
        var isServer = Read("InstallationType")?.StartsWith("Server", StringComparison.OrdinalIgnoreCase) == true;
        var (family, support) = WindowsBuildCatalog.Classify(version.Major, build, isServer);
        var revision = registry.GetValue(RegistryRoot.LocalMachine, CurrentVersion, "UBR") is int ubr ? ubr : 0;

        return new WindowsInfo(
            family, build, revision,
            Read("DisplayVersion") ?? WindowsBuildCatalog.VersionName(build) ?? "Unknown",
            Read("EditionID") ?? "Unknown",
            environment.Architecture,
            support);
    }

    private string? Read(string name) =>
        registry.GetValue(RegistryRoot.LocalMachine, CurrentVersion, name) as string;
}
