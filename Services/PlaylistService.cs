using System.IO;
using Newtonsoft.Json;
using YukuePlayer.Models;

namespace YukuePlayer.Services;

public static class PlaylistService
{
    private static readonly string PlaylistPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "YukuePlayer", "playlists.json");

    public static void Save(List<Playlist> playlists)
    {
        var dir = Path.GetDirectoryName(PlaylistPath);
        if (dir != null && !Directory.Exists(dir))
            Directory.CreateDirectory(dir);
        File.WriteAllText(PlaylistPath, JsonConvert.SerializeObject(playlists, Formatting.Indented));
    }

    public static List<Playlist> Load()
    {
        if (!File.Exists(PlaylistPath)) return new List<Playlist>();
        try
        {
            var json = File.ReadAllText(PlaylistPath);
            return JsonConvert.DeserializeObject<List<Playlist>>(json) ?? new List<Playlist>();
        }
        catch { return new List<Playlist>(); }
    }
}
