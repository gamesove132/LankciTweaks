using System.IO;
using System.Security;
using Microsoft.Win32;

namespace LankciTweaks.WindowsIntegration;

/// <summary>The only class that writes to the registry. Current user only; never elevates.</summary>
public sealed class UserRegistry : IUserRegistry
{
    public RegistryValue Read(string key, string name) => Guard(() =>
    {
        using var sub = Registry.CurrentUser.OpenSubKey(key, writable: false);
        if (sub?.GetValue(name) is not { } value) return RegistryValue.Missing;
        return sub.GetValueKind(name) == RegistryValueKind.DWord && value is int number
            ? RegistryValue.DWord(number)
            : new RegistryValue(RegistryValueState.OtherType);
    });

    public void SetDWord(string key, string name, int value) => Guard(() =>
    {
        using var sub = Registry.CurrentUser.CreateSubKey(key, writable: true);
        sub.SetValue(name, value, RegistryValueKind.DWord);
        return true;
    });

    public void Delete(string key, string name) => Guard(() =>
    {
        using var sub = Registry.CurrentUser.OpenSubKey(key, writable: true);
        sub?.DeleteValue(name, throwOnMissingValue: false);
        return true;
    });

    private static T Guard<T>(Func<T> action)
    {
        try { return action(); }
        catch (Exception e) when (e is SecurityException or UnauthorizedAccessException)
        {
            throw new RegistryAccessException(LankciTweaks.Localization.Loc.T("msg.denied"), e);
        }
        catch (IOException e)
        {
            throw new RegistryAccessException(LankciTweaks.Localization.Loc.T("msg.denied"), e);
        }
    }
}
