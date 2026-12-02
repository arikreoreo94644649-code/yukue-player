namespace YukuePlayer.Models;

public class Song
{
    public string Title { get; set; } = "UNKNOWN";
    public string Artist { get; set; } = "UNKNOWN";
    public string Album { get; set; } = "UNKNOWN";
    public string FilePath { get; set; } = "";
    public string Year { get; set; } = "";
    public string Genre { get; set; } = "";
    public string TrackNumber { get; set; } = "";
    public long DurationMs { get; set; } = 0;

    public string DurationFormatted => FormatTime(DurationMs);

    public static string FormatTime(long ms)
    {
        var s = ms / 1000;
        return $"{s / 60}:{s % 60:D2}";
    }
}
