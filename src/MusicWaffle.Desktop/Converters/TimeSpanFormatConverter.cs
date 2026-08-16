using System;
using System.Globalization;
using Avalonia.Data.Converters;

namespace MusicWaffle.Desktop.Converters;

public class TimeSpanFormatConverter : IValueConverter
{
    private static readonly string[] _timeStringFormats = [@"h\:mm\:ss", @"m\:ss"];
    
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is double seconds)
        {
            var ts = TimeSpan.FromSeconds(seconds);
            return ts.Hours > 0
                ? ts.ToString(@"h\:mm\:ss")
                : ts.ToString(@"m\:ss");
        }
        else // fallback
        {
            return "0:00";
        }
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is string str && !string.IsNullOrWhiteSpace(str))
        {
            if (TimeSpan.TryParseExact(str, _timeStringFormats, CultureInfo.InvariantCulture, out var ts))
            {
                return ts.TotalSeconds;
            }
            else
            {
                return 0d;
            }
        }
        else
        {
            return 0d;
        }
    }
}