using LankciTweaks.WindowsIntegration;
using Microsoft.Win32;
using Xunit;

namespace LankciTweaks.Tests;

/// <summary>
/// Exercises the real registry class on a throwaway key. It never touches a Windows setting.
/// On other operating systems it does nothing.
/// </summary>
public sealed class WindowsRegistryTests
{
    [Fact]
    public void Real_registry_round_trip()
    {
        if (!OperatingSystem.IsWindows()) return;

        var key = @"Software\LankciTweaks.Tests\" + Guid.NewGuid().ToString("N");
        var registry = new UserRegistry();
        try
        {
            Assert.Equal(RegistryValue.Missing, registry.Read(key, "v"));
            registry.SetDWord(key, "v", 3);
            Assert.Equal(RegistryValue.DWord(3), registry.Read(key, "v"));
            registry.Delete(key, "v");
            Assert.Equal(RegistryValue.Missing, registry.Read(key, "v"));

            using (var sub = Registry.CurrentUser.CreateSubKey(key)) sub.SetValue("v", "text");
            Assert.Equal(new RegistryValue(RegistryValueState.OtherType), registry.Read(key, "v"));
        }
        finally
        {
            Registry.CurrentUser.DeleteSubKeyTree(key, throwOnMissingSubKey: false);
        }
    }
}
