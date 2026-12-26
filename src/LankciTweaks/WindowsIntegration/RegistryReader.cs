using System.IO;
using System.Security;
using Microsoft.Win32;

namespace LankciTweaks.WindowsIntegration;

public sealed class RegistryReader : IRegistryReader
{
    public object? GetValue(RegistryRoot root, string key, string name)
    {
        try
        {
            var hive = root == RegistryRoot.CurrentUser ? RegistryHive.CurrentUser : RegistryHive.LocalMachine;
            using var baseKey = RegistryKey.OpenBaseKey(hive, RegistryView.Default);
            using var sub = baseKey.OpenSubKey(key, writable: false);
            return sub?.GetValue(name);
        }
        catch (Exception e) when (e is SecurityException or UnauthorizedAccessException or IOException)
        {
            return null; // shown to the user as "Unknown"
        }
    }
}
