using System;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
#if BUDS_MSIX
using Windows.ApplicationModel;
using Windows.Storage;
#else
using Microsoft.Win32;
#endif

namespace BudsCompanion;

internal sealed record Preferences(string Theme = "System", bool BatteryAlerts = true, RememberedEarbuds? ReconnectHistory = null);

internal static class DesktopSettings
{
#if BUDS_MSIX
    private const string StartupTaskId = "BudsCompanionLogon";
    private static string Folder => ApplicationData.Current.LocalFolder.Path;
#else
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string EntryName = "RedmiBudsCompanion";
    private static readonly string Folder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "RedmiBudsCompanion");
#endif
    private static string SettingsFile => Path.Combine(Folder, "preferences.json");

    public static Preferences Load()
    {
        try
        {
            return JsonSerializer.Deserialize<Preferences>(File.ReadAllText(SettingsFile)) ?? new();
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException)
        {
            return new();
        }
    }

    public static void Save(Preferences preferences)
    {
        Directory.CreateDirectory(Folder);
        File.WriteAllText(SettingsFile + ".tmp", JsonSerializer.Serialize(preferences));
        File.Move(SettingsFile + ".tmp", SettingsFile, true);
    }

#if BUDS_MSIX
    public static async Task<bool> StartsWithWindowsAsync()
    {
        var task = await StartupTask.GetAsync(StartupTaskId);
        return task.State is StartupTaskState.Enabled or StartupTaskState.EnabledByPolicy;
    }

    public static async Task SetStartupAsync(bool enabled)
    {
        var task = await StartupTask.GetAsync(StartupTaskId);
        if (enabled)
        {
            var state = await task.RequestEnableAsync();
            if (state is not (StartupTaskState.Enabled or StartupTaskState.EnabledByPolicy))
                throw new InvalidOperationException(state == StartupTaskState.DisabledByUser
                    ? "Enable Buds Companion in Windows Settings → Apps → Startup."
                    : "Windows did not enable the startup task.");
        }
        else
        {
            if (task.State == StartupTaskState.EnabledByPolicy)
                throw new InvalidOperationException("Your Windows administrator enabled startup by policy.");
            task.Disable();
        }
    }
#else
    public static Task<bool> StartsWithWindowsAsync()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKey);
        return Task.FromResult(key?.GetValue(EntryName) is string);
    }

    public static Task SetStartupAsync(bool enabled)
    {
        using var key = Registry.CurrentUser.CreateSubKey(RunKey);
        if (enabled)
            key.SetValue(EntryName, $"\"{Environment.ProcessPath}\" --background");
        else
            key.DeleteValue(EntryName, false);
        return Task.CompletedTask;
    }
#endif
}
