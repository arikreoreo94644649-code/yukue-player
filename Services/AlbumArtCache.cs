using System.IO;
using System.Windows.Media.Imaging;

namespace YukuePlayer.Services;

public static class AlbumArtCache
{
    private static readonly Dictionary<string, BitmapImage?> Cache = new();
    private static readonly List<string> AccessOrder = new();
    private const int MaxCacheSize = 50;

    public static BitmapImage? GetOrLoad(string filePath)
    {
        if (string.IsNullOrEmpty(filePath)) return null;

        if (Cache.TryGetValue(filePath, out var cached))
        {
            Touch(filePath);
            return cached;
        }

        var art = LoadAlbumArt(filePath);
        if (Cache.Count >= MaxCacheSize)
            EvictOldest();

        Cache[filePath] = art;
        AccessOrder.Add(filePath);
        return art;
    }

    public static void Clear()
    {
        foreach (var bmp in Cache.Values)
            bmp?.StreamSource?.Dispose();
        Cache.Clear();
        AccessOrder.Clear();
    }

    private static BitmapImage? LoadAlbumArt(string path)
    {
        try
        {
            using var file = TagLib.File.Create(path);
            var pics = file.Tag.Pictures;
            if (pics.Length == 0) return null;

            var data = pics[0].Data.Data;
            var bitmap = new BitmapImage();
            using var ms = new MemoryStream(data);
            bitmap.BeginInit();
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.StreamSource = ms;
            bitmap.EndInit();
            bitmap.Freeze();
            return bitmap;
        }
        catch { return null; }
    }

    private static void Touch(string path)
    {
        AccessOrder.Remove(path);
        AccessOrder.Add(path);
    }

    private static void EvictOldest()
    {
        var oldest = AccessOrder[0];
        AccessOrder.RemoveAt(0);
        if (Cache.TryGetValue(oldest, out var bmp))
        {
            bmp?.StreamSource?.Dispose();
            Cache.Remove(oldest);
        }
    }
}
