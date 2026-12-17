using System.IO;
using System.Text.Json;

namespace RagServer.Gui.Services;

/// <summary>
/// Persists GUI settings (server URL, last query) between sessions.
/// </summary>
public sealed class SettingsStore
{
    private static readonly JsonSerializerOptions s_options = new() { WriteIndented = true };

    public static string SettingsPath
    {
        get
        {
            var dir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "RagServerGui");
            Directory.CreateDirectory(dir);
            return Path.Combine(dir, "settings.json");
        }
    }

    public AppSettings Load()
    {
        try
        {
            if (File.Exists(SettingsPath))
            {
                var json = File.ReadAllText(SettingsPath);
                return JsonSerializer.Deserialize<AppSettings>(json) ?? new AppSettings();
            }
        }
        catch
        {
            // Corrupt settings file: fall back to defaults.
        }

        return new AppSettings();
    }

    public void Save(AppSettings settings)
    {
        try
        {
            var json = JsonSerializer.Serialize(settings, s_options);
            File.WriteAllText(SettingsPath, json);
        }
        catch
        {
            // Saving settings must never crash the app.
        }
    }
}

public sealed class AppSettings
{
    public string ServerUrl { get; set; } = "http://localhost:5000";
    public string? LastQuery { get; set; }
    public int SearchLimit { get; set; } = 8;
    public string? LastPath { get; set; }
}
