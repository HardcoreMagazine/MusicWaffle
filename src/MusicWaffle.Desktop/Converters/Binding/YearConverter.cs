using System;
using System.Globalization;
using Avalonia.Data;
using Avalonia.Data.Converters;

namespace MusicWaffle.Desktop.Converters.Binding;

/// <summary>
/// A year of 0 (a file with no year tag) is shown as nothing
/// </summary>
internal class YearConverter : IValueConverter
{
    public static readonly YearConverter Instance = new();
    
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value is string text && int.TryParse(text, CultureInfo.InvariantCulture, out var year) && year == 0
            ? string.Empty
            : value;
    }
    
    [Obsolete("Backward conversion not supported")]
    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return new BindingNotification("Backward conversion not supported");
    }
}