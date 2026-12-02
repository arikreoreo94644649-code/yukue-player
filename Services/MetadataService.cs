using System.IO;
using TagLib;
using YukuePlayer.Models;

namespace YukuePlayer.Services;

public static class MetadataService
{
    private static readonly HashSet<string> AudioExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".mp3", ".flac", ".wav", ".ogg", ".m4a", ".aac", ".wma", ".aiff", ".aif", ".ape", ".opus"
    };

    public static bool IsAudioFile(string path)
    {
        var ext = Path.GetExtension(path);
        return AudioExtensions.Contains(ext);
    }

    public static Song ReadSong(string path)
    {
        var song = new Song { FilePath = path };
        try
        {
            using var file = TagLib.File.Create(path);
            var tag = file.Tag;
            song.Title = string.IsNullOrEmpty(tag.Title) ? Path.GetFileNameWithoutExtension(path) : tag.Title;
            song.Artist = string.IsNullOrEmpty(tag.FirstPerformer) ? "UNKNOWN" : tag.FirstPerformer;
            song.Album = string.IsNullOrEmpty(tag.Album) ? "UNKNOWN" : tag.Album;
            song.Year = tag.Year > 0 ? tag.Year.ToString() : "";
            song.Genre = string.IsNullOrEmpty(tag.FirstGenre) ? "" : tag.FirstGenre;
            song.TrackNumber = tag.Track > 0 ? tag.Track.ToString() : "";
            song.DurationMs = (long)(file.Properties.Duration.TotalMilliseconds);
        }
        catch { }
        return song;
    }

    public static List<Song> ScanFolder(string folderPath)
    {
        var songs = new List<Song>();
        if (!Directory.Exists(folderPath)) return songs;

        try
        {
            var files = Directory.GetFiles(folderPath, "*.*", SearchOption.AllDirectories);
            foreach (var file in files)
            {
                if (IsAudioFile(file))
                {
                    var song = ReadSong(file);
                    songs.Add(song);
                }
            }
        }
        catch { }
        return songs;
    }

    public static List<Song> ScanDefaultFolders()
    {
        var songs = new List<Song>();
        var musicDirs = new[]
        {
            Environment.GetFolderPath(Environment.SpecialFolder.MyMusic),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Music"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), "Music")
        };

        foreach (var dir in musicDirs)
        {
            if (Directory.Exists(dir))
                songs.AddRange(ScanFolder(dir));
        }
        return songs;
    }
}
