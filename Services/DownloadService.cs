using System.IO;
using System.Net;
using System.Net.Http;
using System.Text.RegularExpressions;

namespace YukuePlayer.Services;

public class DownloadService
{
    private static readonly string DownloadDir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "YukuePlayer", "downloads");

    private static readonly HttpClient Client = new()
    {
        Timeout = TimeSpan.FromMinutes(5)
    };

    public event Action<int>? ProgressChanged;
    public event Action<string>? StatusChanged;

    public async Task<(bool Success, string FilePath, string Error)> DownloadAsync(string url)
    {
        if (!Directory.Exists(DownloadDir))
            Directory.CreateDirectory(DownloadDir);

        return await DownloadDirectAsync(url);
    }

    private async Task<(bool Success, string FilePath, string Error)> DownloadDirectAsync(string url)
    {
        try
        {
            StatusChanged?.Invoke("Downloading...");
            var name = url.Split('/').Last().Split('?').First();
            if (string.IsNullOrWhiteSpace(name)) name = $"download_{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}";
            var baseName = Regex.Replace(Path.GetFileNameWithoutExtension(name)[..Math.Min(80, name.Length)], @"[\\/:*?""<>|]", "_");
            var ext = ".mp3";

            var destFile = GetUniquePath(Path.Combine(DownloadDir, $"{baseName}{ext}"));

            using var response = await Client.GetAsync(url, HttpCompletionOption.ResponseHeadersRead);
            if (!response.IsSuccessStatusCode)
                return (false, "", $"HTTP {response.StatusCode}");

            var totalBytes = response.Content.Headers.ContentLength ?? -1;
            using var stream = await response.Content.ReadAsStreamAsync();
            using var fileStream = new FileStream(destFile, FileMode.Create, FileAccess.Write, FileShare.None);

            var buffer = new byte[8192];
            long bytesRead;
            long totalRead = 0;
            var lastProgress = -1;

            while ((bytesRead = await stream.ReadAsync(buffer)) > 0)
            {
                await fileStream.WriteAsync(buffer.AsMemory(0, (int)bytesRead));
                totalRead += bytesRead;
                if (totalBytes > 0)
                {
                    var progress = (int)(totalRead * 100 / totalBytes);
                    if (progress != lastProgress)
                    {
                        lastProgress = progress;
                        ProgressChanged?.Invoke(progress);
                    }
                }
            }

            StatusChanged?.Invoke("Completed");
            return (true, destFile, "");
        }
        catch (Exception ex)
        {
            StatusChanged?.Invoke("Error");
            return (false, "", ex.Message);
        }
    }

    private static string GetUniquePath(string path)
    {
        if (!File.Exists(path)) return path;
        var dir = Path.GetDirectoryName(path)!;
        var name = Path.GetFileNameWithoutExtension(path);
        var ext = Path.GetExtension(path);
        int counter = 1;
        string newPath;
        do
        {
            newPath = Path.Combine(dir, $"{name}_{counter}{ext}");
            counter++;
        } while (File.Exists(newPath));
        return newPath;
    }
}
