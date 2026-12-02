namespace YukuePlayer.Models;

public class Album
{
    public string Name { get; set; } = "UNKNOWN";
    public string Artist { get; set; } = "UNKNOWN";
    public List<Song> Songs { get; set; } = new();
}
