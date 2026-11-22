using System;
using System.Globalization;
using Avalonia.Data.Converters;
using MusicWaffle.Desktop.Services;
using MusicWaffle.Desktop.Services.Formatting;

namespace MusicWaffle.Desktop.Converters.Binding;

public class TimeSpanConverter : IValueConverter
{
    public static readonly TimeSpanConverter Instance = new();
    
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is double seconds)
        {
            return TimeConverterService.DoubleToTimeString(seconds);
        }
        else
        {
            return string.Empty;
        }
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is string str && !string.IsNullOrWhiteSpace(str))
        {
            return TimeConverterService.TimeStringToDouble(str);
        }
        else
        {
            return 0d;
        }
    }
}