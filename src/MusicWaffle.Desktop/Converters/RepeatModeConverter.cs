using System;
using System.Globalization;
using Avalonia.Data.Converters;
using MusicWaffle.Desktop.Models;

namespace MusicWaffle.Desktop.Converters;

public class RepeatModeConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return (RepeatMode)value switch
        {
            RepeatMode.OFF => false, // :unchecked
            RepeatMode.ONE => true, // :checked
            _ => null, // :indeterminate
        };
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value switch
        {
            false => RepeatMode.OFF,
            true => RepeatMode.ONE,
            _ => RepeatMode.ALL
        };
    }
}