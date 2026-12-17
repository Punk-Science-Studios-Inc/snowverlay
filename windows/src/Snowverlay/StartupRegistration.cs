using System.Runtime.InteropServices;
using Microsoft.Win32;
using Windows.ApplicationModel;
using Windows.ApplicationModel.Activation;

namespace Snowverlay;

// The installer build uses the per-user Run key. The Microsoft Store (MSIX) build cannot,
// because package registry writes are private, so it uses the manifest's startup task.
internal static class StartupRegistration
{
    private const string KeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string TaskId = "SnowverlayStartup";
    private const int NoPackage = 15700;

    internal static bool Packaged { get; } = IsPackaged();

    internal static bool LaunchedByStartupTask()
    {
        if (!Packaged)
            return false;
        try { return AppInstance.GetActivatedEventArgs()?.Kind == ActivationKind.StartupTask; }
        catch (COMException) { return false; }
    }

    internal static async Task<bool> GetEnabledAsync()
    {
        if (Packaged)
        {
            var task = await StartupTask.GetAsync(TaskId);
            return task.State is StartupTaskState.Enabled or StartupTaskState.EnabledByPolicy;
        }
        using var key = Registry.CurrentUser.OpenSubKey(KeyPath);
        return key?.GetValue("Snowverlay") is string;
    }

    // Returns a message for the user when Windows refuses the change.
    internal static async Task<string?> SetEnabledAsync(bool enabled)
    {
        if (Packaged)
        {
            var task = await StartupTask.GetAsync(TaskId);
            if (!enabled)
            {
                task.Disable();
                return null;
            }
            return await task.RequestEnableAsync() switch
            {
                StartupTaskState.Enabled or StartupTaskState.EnabledByPolicy => null,
                StartupTaskState.DisabledByUser => "Startup is turned off in Task Manager. Turn on Snowverlay under Startup apps.",
                _ => "Startup is turned off by your organization's policy."
            };
        }
        using var key = Registry.CurrentUser.CreateSubKey(KeyPath);
        if (enabled)
            key.SetValue("Snowverlay", $"\"{Environment.ProcessPath}\" --background");
        else
            key.DeleteValue("Snowverlay", throwOnMissingValue: false);
        return null;
    }

    private static bool IsPackaged()
    {
        var length = 0u;
        return NativeWindows.GetCurrentPackageFullName(ref length, null) != NoPackage;
    }
}
