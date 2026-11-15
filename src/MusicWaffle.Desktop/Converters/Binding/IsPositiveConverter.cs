using System;
using System.Globalization;
using Avalonia.Data;
using Avalonia.Data.Converters;

namespace MusicWaffle.Desktop.Converters.Binding;

internal class IsPositiveConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value is int number && number > 0;
    }
    
    [Obsolete("Backward conversion not supported")]
    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return new BindingNotification("Backward conversion not supported");
    }
}