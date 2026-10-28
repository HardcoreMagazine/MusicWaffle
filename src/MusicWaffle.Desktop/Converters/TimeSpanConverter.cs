using System;
using System.Globalization;
using Avalonia.Data.Converters;
using MusicWaffle.Desktop.Services;

namespace MusicWaffle.Desktop.Converters;

public class TimeSpanConverter : IValueConverter
{
    public static readonly TimeSpanConverter Instance = new();
    private const string FallBackString = "0:00";
    
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is double seconds)
        {
            return TimeConverterService.DoubleToTimeString(seconds);
        }
        else
        {
            return FallBackString;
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