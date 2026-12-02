using System.IO;
using Newtonsoft.Json;

namespace YukuePlayer.Services;

public class SettingsService
{
    private static readonly string SettingsPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "YukuePlayer", "settings.json");

    public float FontSize { get; set; } = 12f;
    public int SleepTimerMinutes { get; set; } = 0;
    public string? MusicFolder { get; set; }
    public int AlbumArtSize { get; set; } = 240;
    public float ButtonScale { get; set; } = 1f;
    public bool DiscordEnabled { get; set; }
    public Dictionary<int, float> EqBands { get; set; } = new();

    public void Save()
    {
        var dir = Path.GetDirectoryName(SettingsPath);
        if (dir != null && !Directory.Exists(dir))
            Directory.CreateDirectory(dir);
        File.WriteAllText(SettingsPath, JsonConvert.SerializeObject(this, Formatting.Indented));
    }

    public static SettingsService Load()
    {
        if (File.Exists(SettingsPath))
        {
            try
            {
                var json = File.ReadAllText(SettingsPath);
                return JsonConvert.DeserializeObject<SettingsService>(json) ?? new SettingsService();
            }
            catch { }
        }
        return new SettingsService();
    }
}
