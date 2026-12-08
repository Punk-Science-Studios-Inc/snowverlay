using Microsoft.Win32;

namespace Snowwin;

internal static class StartupRegistration
{
    private const string KeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";

    internal static bool Enabled
    {
        get
        {
            using var key = Registry.CurrentUser.OpenSubKey(KeyPath);
            return key?.GetValue("Snowwin") is string;
        }
    }

    internal static void SetEnabled(bool enabled)
    {
        using var key = Registry.CurrentUser.CreateSubKey(KeyPath);
        if (enabled)
            key.SetValue("Snowwin", $"\"{Environment.ProcessPath}\" --background");
        else
            key.DeleteValue("Snowwin", throwOnMissingValue: false);
    }
}
