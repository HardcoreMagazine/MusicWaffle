using System;
using System.Globalization;
using Avalonia.Data;
using Avalonia.Data.Converters;
using MusicWaffle.Desktop.Services;
using MusicWaffle.Desktop.Services.Formatting;

namespace MusicWaffle.Desktop.Converters.Binding;

internal class BytesConverter : IValueConverter
{
    public static readonly BytesConverter Instance = new();
    
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is long bytes)
        {
            return BytesConverterService.BytesToNamedString(bytes);
        }
        else // fallback
        {
            return string.Empty;
        }
    }
    
    [Obsolete("Backward conversion not supported")]
    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return new BindingNotification("Backward conversion not supported");
    }
}