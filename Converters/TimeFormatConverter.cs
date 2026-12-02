using System.Globalization;
using System.Windows.Data;
using YukuePlayer.Models;

namespace YukuePlayer.Converters;

public class TimeFormatConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is long ms)
            return Song.FormatTime(ms);
        return "0:00";
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotImplementedException();
}
