using System;
using System.Globalization;
using Avalonia.Data;
using Avalonia.Data.Converters;
using MusicWaffle.Desktop.Models.Settings;
using MusicWaffle.Localization;

namespace MusicWaffle.Desktop.Converters.Binding;

public class TableRowDensityConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is TableRowDensity density)
        {
            return LocalizationManager.Instance[$"Settings_TableRowDensity{density}"];
        }
        else
        {
            // default / fallback
            return string.Empty;
        }
    }
    
    [Obsolete("Backward conversion not supported")]
    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return new BindingNotification("Backward conversion not supported");
    }
}
