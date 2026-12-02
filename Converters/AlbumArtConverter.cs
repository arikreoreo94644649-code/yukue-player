using System.Globalization;
using System.Windows.Data;
using System.Windows.Media.Imaging;
using YukuePlayer.Services;

namespace YukuePlayer.Converters;

public class AlbumArtConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is string path && !string.IsNullOrEmpty(path))
            return AlbumArtCache.GetOrLoad(path) ?? (object)FallbackImage();
        return FallbackImage();
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotImplementedException();

    private static BitmapImage? _fallback;
    private static BitmapImage FallbackImage()
    {
        // Return a small transparent placeholder
        if (_fallback == null)
        {
            _fallback = new BitmapImage();
            using var ms = new System.IO.MemoryStream(new byte[] {
                0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x00, 0x00, 0x0D,
                0x49, 0x48, 0x44, 0x52, 0x00, 0x00, 0x00, 0x01, 0x00, 0x00, 0x00, 0x01,
                0x08, 0x06, 0x00, 0x00, 0x00, 0x1F, 0x15, 0xC4, 0x89, 0x00, 0x00, 0x00,
                0x0A, 0x49, 0x44, 0x41, 0x54, 0x78, 0x9C, 0x62, 0x00, 0x00, 0x00, 0x02,
                0x00, 0x01, 0xE5, 0x27, 0xDE, 0xFC, 0x00, 0x00, 0x00, 0x00, 0x49, 0x45,
                0x4E, 0x44, 0xAE, 0x42, 0x60, 0x82
            });
            _fallback.BeginInit();
            _fallback.CacheOption = BitmapCacheOption.OnLoad;
            _fallback.StreamSource = ms;
            _fallback.EndInit();
            _fallback.Freeze();
        }
        return _fallback;
    }
}
