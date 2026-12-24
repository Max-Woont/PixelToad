using System.Text.Json;
using System.Text.Json.Serialization;

namespace PixelToad;

internal sealed class UserSettings
{
    public AppLanguage Language { get; set; } = Localization.DetectSystemLanguage();
    public ToadPalette Palette { get; set; } = ToadPalette.SwampToad;
    public int Scale { get; set; } = 3;
    public TaskbarPerchMode PerchMode { get; set; } = TaskbarPerchMode.TopEdge;
    public bool TongueAttackEnabled { get; set; } = true;
    public bool NudgeCursorOnHit { get; set; } = true;
    public bool GameModeEnabled { get; set; } = true;
    public bool SoundEnabled { get; set; } = true;

    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private static string SettingsFilePath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "PixelToad",
        "settings.json");

    public static UserSettings Load()
    {
        try
        {
            string path = SettingsFilePath;
            if (File.Exists(path))
            {
                string json = File.ReadAllText(path);
                var loaded = JsonSerializer.Deserialize<UserSettings>(json, JsonOpts);
                if (loaded != null)
                {
                    loaded.Scale = Math.Clamp(loaded.Scale, 2, 5);
                    return loaded;
                }
            }
        }
        catch
        {
            // Fall back to defaults
        }

        return new UserSettings();
    }

    public void Save()
    {
        try
        {
            string path = SettingsFilePath;
            string? dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);
            File.WriteAllText(path, JsonSerializer.Serialize(this, JsonOpts));
        }
        catch
        {
            // Ignore disk errors
        }
    }
}
