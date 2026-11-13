using System;
using System.Globalization;
using Avalonia.Data.Converters;
using MusicWaffle.Desktop.Models.Player;

namespace MusicWaffle.Desktop.Converters.Binding;

public class RepeatModeConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return (Repeat)value switch
        {
            Repeat.Off => false, // :unchecked
            Repeat.One => true, // :checked
            _ => null, // :indeterminate
        };
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value switch
        {
            false => Repeat.Off,
            true => Repeat.One,
            _ => Repeat.All
        };
    }
}