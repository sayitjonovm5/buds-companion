using System;
using System.IO;
using System.Text.Json;
using Microsoft.Win32;

namespace BudsCompanion;

internal sealed record Preferences(string Theme = "System", bool BatteryAlerts = true);

internal static class DesktopSettings
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string EntryName = "RedmiBudsCompanion";
    private static readonly string Folder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "RedmiBudsCompanion");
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

    public static bool StartsWithWindows()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKey);
        return key?.GetValue(EntryName) is string;
    }

    public static void SetStartup(bool enabled)
    {
        using var key = Registry.CurrentUser.CreateSubKey(RunKey);
        if (enabled)
            key.SetValue(EntryName, $"\"{Environment.ProcessPath}\" --background");
        else
            key.DeleteValue(EntryName, false);
    }
}
