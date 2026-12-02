namespace YukuePlayer.Models;

public class Playlist
{
    public string Name { get; set; } = "";
    public List<string> SongPaths { get; set; } = new();
}
