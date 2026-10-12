using System;
using System.Globalization;
using Avalonia.Data.Converters;
using MusicWaffle.Desktop.Models;
using MusicWaffle.Desktop.Models.Player;

namespace MusicWaffle.Desktop.Converters;

public class RepeatModeConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return (Repeat)value switch
        {
            Repeat.OFF => false, // :unchecked
            Repeat.ONE => true, // :checked
            _ => null, // :indeterminate
        };
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value switch
        {
            false => Repeat.OFF,
            true => Repeat.ONE,
            _ => Repeat.ALL
        };
    }
}