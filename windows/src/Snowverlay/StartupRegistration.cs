using Microsoft.Win32;

namespace Snowverlay;

internal static class StartupRegistration
{
    private const string KeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";

    internal static bool Enabled
    {
        get
        {
            using var key = Registry.CurrentUser.OpenSubKey(KeyPath);
            return key?.GetValue("Snowverlay") is string;
        }
    }

    internal static void SetEnabled(bool enabled)
    {
        using var key = Registry.CurrentUser.CreateSubKey(KeyPath);
        if (enabled)
            key.SetValue("Snowverlay", $"\"{Environment.ProcessPath}\" --background");
        else
            key.DeleteValue("Snowverlay", throwOnMissingValue: false);
    }
}
